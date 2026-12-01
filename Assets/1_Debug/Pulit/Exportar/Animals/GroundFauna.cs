using System;
using UnityEngine;
using Unity.Profiling;
using Random = UnityEngine.Random;

[DefaultExecutionOrder(1100)]
[RequireComponent(typeof(ParticleSystem))]
[DisallowMultipleComponent]
public class GroundFauna : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private Transform player;
    [SerializeField] private Camera playerCamera;
    [SerializeField] private LayerMask groundMask;

    [Header("Populacao")]
    [Min(1)][SerializeField] private int maxAnimals = 60;
    [Min(1)][SerializeField] private int groupSize = 8;
    [SerializeField] private float groupRadius = 2.5f;
    [SerializeField] private float spawnInterval = 0.5f;
    [SerializeField] private float minSpawnDistance = 12f;
    [SerializeField] private float maxSpawnDistance = 25f;
    [SerializeField] private float despawnDistance = 40f;

    [Header("Smart Spawn e Despawn")]
    [SerializeField] private bool spawnOutsideView = true;
    [SerializeField] private bool despawnOutsideView = true;
    [Min(0)][SerializeField] private float visibilityPadding = 0.5f;
    [Min(1)][SerializeField] private int spawnAttempts = 12;

    [Header("Spawn Direcional")]
    [SerializeField] private bool smartDirectionalSpawn = true;
    [SerializeField] private Transform directionReference;
    [SerializeField] private bool useMovementDirection = true;
    [Min(0)][SerializeField] private float minMovementSpeed = 0.15f;
    [Range(0f, 1f)][SerializeField] private float frontSpawnProbability = 0.8f;
    [Range(30f, 180f)][SerializeField] private float frontSpawnAngle = 160f;
    [SerializeField] private float rearMaxSpawnDistance = 18f;
    [SerializeField] private float rearDespawnDistance = 25f;

    [Header("Oclusao")]
    [SerializeField] private bool checkOcclusion = true;
    [Tooltip("Se vazio, usa Ground Mask. Inclua somente obstaculos visualmente opacos.")]
    [SerializeField] private LayerMask occlusionMask;
    [Min(0)][SerializeField] private float occlusionSafetyMargin = 0.15f;
    [SerializeField] private bool useTwoOcclusionSamples = true;

    [Header("Reciclagem")]
    [SerializeField] private bool recycleHiddenAnimals = true;
    [Min(0)][SerializeField] private float rearRecycleDistance = 14f;
    [Range(0f, 1f)][SerializeField] private float rearRetention = 0.3f;
    [Range(0f, 1f)][SerializeField] private float maxRearSpawnFraction = 0.35f;
    [Tooltip("Zero desativa o limite absoluto. Acima deste valor pode remover mesmo visivel.")]
    [Min(0)][SerializeField] private float hardDespawnDistance = 0f;

    [Header("Movimentacao")]
    [SerializeField] private float walkSpeed = 0.35f;
    [SerializeField] private float fleeSpeed = 2.2f;
    [SerializeField] private float fleeRadius = 4f;
    [SerializeField] private float wanderSpeed = 0.3f;
    [Min(0)][SerializeField] private float turnSpeed = 540f;

    [Header("Superficie")]
    [SerializeField] private float rayHeight = 3f;
    [SerializeField] private float rayDistance = 8f;
    [SerializeField] private float surfaceOffset = 0.015f;
    [SerializeField] private float maxSlope = 55f;
    [SerializeField] private float maxStepHeight = 0.25f;
    [SerializeField] private bool checkMovementObstacles = false;
    [Min(0)][SerializeField] private float obstacleProbeHeight = 0.035f;

    [Header("Rotacao")]
    [SerializeField] private bool alignToSurface = true;
    [SerializeField] private Vector3 rotationOffset;

    [Header("Visual")]
    [SerializeField] private Vector2 sizeRange = new Vector2(0.08f, 0.16f);

    [Header("Performance")]
    [Min(0.02f)][SerializeField] private float nearGroundInterval = 0.08f;
    [Min(0.02f)][SerializeField] private float farGroundInterval = 0.20f;
    [Min(0)][SerializeField] private float nearGroundDistance = 8f;
    [Min(1)][SerializeField] private int maxGroundChecksPerFrame = 12;
    [Min(0.05f)][SerializeField] private float populationCheckInterval = 0.25f;
    [Min(1)][SerializeField] private int maxSpawnCandidatesPerTick = 24;
    [Min(1)][SerializeField] private int maxSpawnOcclusionRaysPerTick = 24;
    [Min(1)][SerializeField] private int maxPopulationOcclusionRaysPerTick = 16;

    [Header("Debug")]
    [SerializeField] private bool showGizmos = true;
    [SerializeField] private bool showSpawnPoints = false;
    [SerializeField] private int activeAnimals;
    [Tooltip("Estimativa: frustum e oclusao apenas para candidatos a remocao.")]
    [SerializeField] private int visibleAnimals;
    [Tooltip("Estimativa atualizada nos ticks de populacao.")]
    [SerializeField] private int hiddenAnimals;
    [SerializeField] private int frontAnimals;
    [SerializeField] private int rearAnimals;
    [SerializeField] private int recyclableAnimals;
    [SerializeField] private int recycledTotal;
    [SerializeField] private int despawnedTotal;
    [SerializeField] private int spawnedTotal;
    [SerializeField] private int groundRaysLastFrame;
    [SerializeField] private int obstacleRaysLastFrame;
    [SerializeField] private int spawnGroundRaysLastTick;
    [SerializeField] private int spawnOcclusionRaysLastTick;
    [SerializeField] private int populationOcclusionRaysLastTick;
    [SerializeField] private int spawnCandidatesLastTick;

    private const float ParticleLifetime = 3600f;
    private const float Epsilon = 0.00001f;
    private static readonly ProfilerMarker FrameMarker = new ProfilerMarker("GroundFauna.Frame");
    private static readonly ProfilerMarker MotionMarker = new ProfilerMarker("GroundFauna.Motion");
    private static readonly ProfilerMarker PopulationMarker = new ProfilerMarker("GroundFauna.Population");
    private static readonly ProfilerMarker SpawnMarker = new ProfilerMarker("GroundFauna.Spawn");

    private struct AnimalState
    {
        public bool active;
        public uint seed;
        public int seenFrame;
        public Vector3 from;
        public Vector3 to;
        public Quaternion fromRotation;
        public Quaternion toRotation;
        public Vector3 direction;
        public Vector3 normal;
        public float segmentStart;
        public float segmentEnd;
        public float nextProbe;
        public float phase;
        public float retentionRoll;
        public bool fleeing;
    }

    private struct SpawnPoint
    {
        public Vector3 position;
        public Vector3 normal;
        public Vector3 direction;
        public float size;
    }

    private ParticleSystem ps;
    private ParticleSystem.Particle[] particles;
    private AnimalState[] states;
    private int[] recycleIndices;
    private SpawnPoint[] spawnPoints;
    private readonly Plane[] cameraPlanes = new Plane[6];
    private int capacity;
    private int probeCursor;
    private int populationCursor;
    private int freeCursor;
    private int recycleCount;
    private int lastSpawnPointCount;

    private bool cameraReady;
    private bool hasPreviousPlayerPosition;
    private Vector3 previousPlayerPosition;
    private Vector3 playerPosition;
    private Vector3 spawnForward = Vector3.forward;
    private float frontCos;
    private float slopeCos;
    private float nextPopulationCheck;
    private float nextSpawn;
    private Quaternion visualRotationOffset;
    private bool cachedAlignToSurface;
    private Vector3 cachedRotationOffset;

    private void Awake()
    {
        ps = GetComponent<ParticleSystem>();
        capacity = Mathf.Max(1, maxAnimals);
        particles = new ParticleSystem.Particle[capacity];
        states = new AnimalState[capacity];
        recycleIndices = new int[capacity];
        spawnPoints = new SpawnPoint[capacity];
        if (playerCamera == null) playerCamera = Camera.main;
        visualRotationOffset = Quaternion.Euler(rotationOffset);
        cachedRotationOffset = rotationOffset;
        cachedAlignToSurface = alignToSurface;
        ConfigureParticleSystem();
    }

    private void OnEnable()
    {
        if (ps == null) return;
        ResetPopulation();
    }

    private void OnDisable()
    {
        if (ps != null)
            ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        activeAnimals = visibleAnimals = hiddenAnimals = 0;
        frontAnimals = rearAnimals = recyclableAnimals = 0;
    }

    // Pode ser chamado apos respawn ou teleporte, se desejar limpar a fauna antiga.
    public void ResetPopulation()
    {
        if (ps == null || states == null) return;
        Array.Clear(states, 0, states.Length);
        ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (isActiveAndEnabled) ps.Play(false);
        probeCursor = populationCursor = freeCursor = recycleCount = 0;
        lastSpawnPointCount = 0;
        hasPreviousPlayerPosition = false;
        nextPopulationCheck = nextSpawn = Time.time;
        activeAnimals = visibleAnimals = hiddenAnimals = 0;
        frontAnimals = rearAnimals = recyclableAnimals = 0;
        recycledTotal = despawnedTotal = spawnedTotal = 0;
        groundRaysLastFrame = obstacleRaysLastFrame = 0;
        spawnGroundRaysLastTick = spawnOcclusionRaysLastTick = 0;
        populationOcclusionRaysLastTick = spawnCandidatesLastTick = 0;
    }

    private void ConfigureParticleSystem()
    {
        var main = ps.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = capacity;
        main.startLifetime = ParticleLifetime;
        main.startSpeed = 0f;
        main.gravityModifier = 0f;
        main.startRotation3D = true;
        main.loop = true;
        main.prewarm = false;
        main.simulationSpeed = 1f;
        main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
        main.stopAction = ParticleSystemStopAction.None;
        main.ringBufferMode = ParticleSystemRingBufferMode.Disabled;

        var emission = ps.emission; emission.enabled = false;
        var shape = ps.shape; shape.enabled = false;
        var noise = ps.noise; noise.enabled = false;
        var velocity = ps.velocityOverLifetime; velocity.enabled = false;
        var force = ps.forceOverLifetime; force.enabled = false;
        var limit = ps.limitVelocityOverLifetime; limit.enabled = false;
        var external = ps.externalForces; external.enabled = false;
        var inherit = ps.inheritVelocity; inherit.enabled = false;
        var collision = ps.collision; collision.enabled = false;
        var rotation = ps.rotationOverLifetime; rotation.enabled = false;
        var rotationSpeed = ps.rotationBySpeed; rotationSpeed.enabled = false;
        // Nao altera Renderer, Material ou Texture Sheet Animation.
    }

    private void LateUpdate()
    {
        if (player == null || ps == null || Time.deltaTime <= 0f) return;
        using (FrameMarker.Auto())
        {
            float now = Time.time;
            float dt = Time.deltaTime;
            int frame = Time.frameCount;
            playerPosition = player.position;
            UpdateDirection(dt);
            frontCos = Mathf.Cos(frontSpawnAngle * 0.5f * Mathf.Deg2Rad);
            slopeCos = Mathf.Cos(maxSlope * Mathf.Deg2Rad);
            if (cachedRotationOffset != rotationOffset || cachedAlignToSurface != alignToSurface)
            {
                visualRotationOffset = Quaternion.Euler(rotationOffset);
                cachedRotationOffset = rotationOffset;
                cachedAlignToSurface = alignToSurface;
            }
            groundRaysLastFrame = obstacleRaysLastFrame = 0;

            int count = ps.GetParticles(particles);
            int liveCount;
            using (MotionMarker.Auto()) liveCount = UpdateMotion(count, frame, now);

            bool checkPopulation = now >= nextPopulationCheck || now >= nextSpawn;
            int pendingSpawn = 0;
            if (checkPopulation)
            {
                nextPopulationCheck = now + populationCheckInterval;
                UpdateCameraPlanes();
                using (PopulationMarker.Auto())
                    liveCount = ScanPopulation(count, liveCount);

                if (now >= nextSpawn)
                {
                    nextSpawn = now + spawnInterval;
                    using (SpawnMarker.Auto())
                        pendingSpawn = PrepareSpawn(liveCount);
                }
            }

            // Unica escrita do buffer por frame. Vida negativa remove particula.
            if (count > 0) ps.SetParticles(particles, count);
            if (pendingSpawn > 0)
            {
                using (SpawnMarker.Auto()) EmitPrepared(pendingSpawn, frame, now);
            }
            activeAnimals = ps.particleCount;
        }
    }

    private void UpdateDirection(float dt)
    {
        Transform reference = directionReference != null ? directionReference : player;
        Vector3 forward = reference.forward;
        forward.y = 0f;
        if (useMovementDirection && hasPreviousPlayerPosition)
        {
            Vector3 displacement = playerPosition - previousPlayerPosition;
            displacement.y = 0f;
            float threshold = minMovementSpeed * dt;
            // Ignora deslocamentos bruscos de teleporte.
            if (displacement.sqrMagnitude > threshold * threshold && displacement.sqrMagnitude < 100f)
                forward = displacement;
        }
        if (forward.sqrMagnitude > Epsilon) spawnForward = forward.normalized;
        previousPlayerPosition = playerPosition;
        hasPreviousPlayerPosition = true;
    }

    private int SlotOf(uint seed)
    {
        return (int)((seed - 1u) % (uint)capacity);
    }

    private uint NewSeed(int slot)
    {
        // Seed codifica um slot estavel mesmo quando GetParticles muda a ordem.
        // Mantem variacao para o flipbook e para o movimento individual.
        int maxCycle = (int)Math.Min(1000000u, (uint.MaxValue - (uint)capacity) / (uint)capacity);
        uint cycle = (uint)Random.Range(1, maxCycle + 1);
        return cycle * (uint)capacity + (uint)slot + 1u;
    }

    private int UpdateMotion(int count, int frame, float now)
    {
        int live = 0;
        int start = count == 0 ? 0 : probeCursor % count;
        float nearSqr = nearGroundDistance * nearGroundDistance;
        float fleeSqr = fleeRadius * fleeRadius;

        for (int n = 0; n < count; n++)
        {
            int i = (start + n) % count;
            var p = particles[i];
            if (p.remainingLifetime <= 0f || p.randomSeed == 0u)
            {
                p.remainingLifetime = -1f;
                particles[i] = p;
                continue;
            }
            int slot = SlotOf(p.randomSeed);
            ref AnimalState state = ref states[slot];
            if (!state.active || state.seed != p.randomSeed)
            {
                // O emissor pertence exclusivamente a este script.
                p.remainingLifetime = -1f;
                particles[i] = p;
                continue;
            }
            state.seenFrame = frame;
            live++;

            float duration = Mathf.Max(0.0001f, state.segmentEnd - state.segmentStart);
            float t = Mathf.Clamp01((now - state.segmentStart) / duration);
            Vector3 position = Vector3.LerpUnclamped(state.from, state.to, t);
            Quaternion rotation = Quaternion.Slerp(state.fromRotation, state.toRotation, t);
            Vector3 away = position - playerPosition;
            bool fleeing = away.sqrMagnitude < fleeSqr;
            bool fleeChanged = fleeing != state.fleeing;
            // Ao entrar/sair da fuga, invalida o segmento na proxima consulta disponivel.
            bool due = now >= state.nextProbe || fleeChanged;

            if (due && groundRaysLastFrame < maxGroundChecksPerFrame)
            {
                float interval = (fleeing || away.sqrMagnitude <= nearSqr)
                    ? nearGroundInterval : farGroundInterval;
                ProbeNext(ref state, position, rotation, away, fleeing, now, interval);
            }

            p.position = position;
            p.rotation3D = rotation.eulerAngles;
            p.velocity = Vector3.zero;
            if (p.remainingLifetime < 2f) p.remainingLifetime = ParticleLifetime;
            particles[i] = p;
        }
        // Rotacao de prioridade evita que os ultimos animais fiquem sem consultas.
        if (count > 0) probeCursor = (start + Mathf.Max(1, maxGroundChecksPerFrame)) % count;
        for (int i = 0; i < capacity; i++)
            if (states[i].active && states[i].seenFrame != frame) states[i].active = false;
        return live;
    }

    private void ProbeNext(ref AnimalState s, Vector3 position, Quaternion rotation,
        Vector3 away, bool fleeing, float now, float interval)
    {
        float angle = Mathf.PerlinNoise(s.phase, now * wanderSpeed) * Mathf.PI * 4f;
        Vector3 desired = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
        float speed = walkSpeed;
        if (fleeing)
        {
            away.y = 0f;
            if (away.sqrMagnitude > Epsilon)
                desired = (away.normalized + desired * 0.3f).normalized;
            speed = fleeSpeed;
        }
        // Interpola a direcao no tempo da consulta, nao na taxa de quadros.
        Vector3 direction = Vector3.RotateTowards(s.direction, desired,
            turnSpeed * Mathf.Deg2Rad * interval, 0f);
        direction.y = 0f;
        if (direction.sqrMagnitude < Epsilon) direction = desired;
        direction.Normalize();

        s.from = s.to = position;
        s.fromRotation = s.toRotation = rotation;
        s.segmentStart = now;
        s.segmentEnd = now + interval;
        s.nextProbe = s.segmentEnd;
        s.fleeing = fleeing;
        s.direction = direction;
        if (speed <= 0f) return;

        Vector3 target = position + direction * (speed * interval);
        if (!FindMoveGround(position, target, out RaycastHit hit))
        {
            TurnAway(ref s, direction);
            return;
        }
        Vector3 surface = hit.point + hit.normal * surfaceOffset;
        if (Mathf.Abs(surface.y - position.y) > maxStepHeight)
        {
            TurnAway(ref s, direction);
            return;
        }
        if (checkMovementObstacles && IsMovementBlocked(position, surface))
        {
            TurnAway(ref s, direction);
            return;
        }
        s.to = surface;
        s.normal = hit.normal;
        s.toRotation = GetRotation(direction, hit.normal);
    }

    private void TurnAway(ref AnimalState s, Vector3 direction)
    {
        float sign = Random.value < 0.5f ? -1f : 1f;
        s.direction = Quaternion.AngleAxis(sign * Random.Range(75f, 145f), Vector3.up) * direction;
        s.toRotation = GetRotation(s.direction, s.normal);
    }

    private bool FindMoveGround(Vector3 current, Vector3 target, out RaycastHit hit)
    {
        // Consulta curta: evita pegar um teto muito acima da barata.
        float up = maxStepHeight + surfaceOffset + 0.05f;
        Vector3 origin = new Vector3(target.x, current.y + up, target.z);
        groundRaysLastFrame++;
        return Physics.Raycast(origin, Vector3.down, out hit, up + maxStepHeight + 0.05f,
                   groundMask, QueryTriggerInteraction.Ignore) && hit.normal.y >= slopeCos;
    }

    private bool IsMovementBlocked(Vector3 from, Vector3 to)
    {
        Vector3 offset = Vector3.up * obstacleProbeHeight;
        obstacleRaysLastFrame++;
        return Physics.Linecast(from + offset, to + offset, EffectiveOcclusionMask(), QueryTriggerInteraction.Ignore);
    }

    private bool FindSpawnGround(Vector3 candidate, out RaycastHit hit)
    {
        spawnGroundRaysLastTick++;
        return Physics.Raycast(candidate + Vector3.up * rayHeight, Vector3.down,
                   out hit, rayDistance, groundMask, QueryTriggerInteraction.Ignore)
               && hit.normal.y >= slopeCos;
    }

    private Quaternion GetRotation(Vector3 direction, Vector3 normal)
    {
        Vector3 up = alignToSurface ? normal : Vector3.up;
        Vector3 tangent = Vector3.ProjectOnPlane(direction, up);
        if (tangent.sqrMagnitude < Epsilon) tangent = Vector3.ProjectOnPlane(Vector3.forward, up);
        return Quaternion.LookRotation(-up, tangent.normalized) * visualRotationOffset;
    }

    private bool IsFront(Vector3 difference)
    {
        if (!smartDirectionalSpawn) return true;
        difference.y = 0f;
        float sqr = difference.sqrMagnitude;
        if (sqr < Epsilon) return true;
        // O cone e limitado a 180 graus, portanto cos >= 0 (com tolerancia).
        float dot = Vector3.Dot(spawnForward, difference);
        return dot >= frontCos * Mathf.Sqrt(sqr);
    }

    private int EffectiveOcclusionMask()
    {
        return occlusionMask.value != 0 ? occlusionMask.value : groundMask.value;
    }

    private void UpdateCameraPlanes()
    {
        if (playerCamera == null) playerCamera = Camera.main;
        cameraReady = playerCamera != null && playerCamera.isActiveAndEnabled;
        if (cameraReady) GeometryUtility.CalculateFrustumPlanes(playerCamera, cameraPlanes);
    }

    private bool IsInsideCamera(Vector3 position, float size)
    {
        if (!cameraReady) return true;
        float extent = Mathf.Max(0.01f, size) * 0.75f + visibilityPadding;
        return GeometryUtility.TestPlanesAABB(cameraPlanes,
            new Bounds(position, Vector3.one * (extent * 2f)));
    }

    // Oculto = fora do frustum OU bloqueado por geometria fisica opaca.
    // Se faltar camera/orcamento, trata como visivel (comportamento conservador).
    private bool IsHidden(Vector3 position, float size, ref int budget, ref int used)
    {
        if (!cameraReady) return false;
        if (!IsInsideCamera(position, size)) return true;
        if (!checkOcclusion || EffectiveOcclusionMask() == 0 || budget <= 0) return false;
        Vector3 sample = position + Vector3.up * Mathf.Max(0.02f, size * 0.15f);
        if (!RayBlocked(sample, ref budget, ref used)) return false;
        if (!useTwoOcclusionSamples) return true;
        Vector3 upper = position + Vector3.up * Mathf.Max(0.04f, size * 0.7f);
        return RayBlocked(upper, ref budget, ref used);
    }

    private bool RayBlocked(Vector3 target, ref int budget, ref int used)
    {
        if (budget <= 0) return false;
        Vector3 origin = playerCamera.transform.position;
        Vector3 delta = target - origin;
        float length = delta.magnitude;
        float maxDistance = length - occlusionSafetyMargin;
        if (maxDistance <= 0.001f) return false;
        budget--;
        used++;
        return Physics.Raycast(origin, delta / length, maxDistance,
            EffectiveOcclusionMask(), QueryTriggerInteraction.Ignore);
    }

    private int ScanPopulation(int count, int live)
    {
        recycleCount = 0;
        frontAnimals = rearAnimals = visibleAnimals = hiddenAnimals = 0;
        populationOcclusionRaysLastTick = 0;
        int budget = maxPopulationOcclusionRaysPerTick;
        int start = count == 0 ? 0 : populationCursor % count;
        float rearRecycleSqr = rearRecycleDistance * rearRecycleDistance;
        for (int n = 0; n < count; n++)
        {
            int i = (start + n) % count;
            var p = particles[i];
            if (p.remainingLifetime <= 0f) continue;
            Vector3 delta = p.position - playerPosition;
            bool front = IsFront(delta);
            float radius = front ? despawnDistance : rearDespawnDistance;
            bool outside = delta.sqrMagnitude > radius * radius;
            bool hard = hardDespawnDistance > 0f &&
                        delta.sqrMagnitude > hardDespawnDistance * hardDespawnDistance;
            Vector3 horizontal = delta; horizontal.y = 0f;
            bool canRecycle = recycleHiddenAnimals && smartDirectionalSpawn && !front &&
                horizontal.sqrMagnitude >= rearRecycleSqr &&
                states[SlotOf(p.randomSeed)].retentionRoll >= rearRetention;

            // So consulta oclusao de animais relevantes para remocao/reciclagem.
            // Os demais contadores usam apenas o frustum (estimativa conservadora).
            bool hidden = cameraReady && !IsInsideCamera(p.position, p.startSize);
            if (!hidden && !hard && (outside || canRecycle))
                hidden = IsHidden(p.position, p.startSize, ref budget, ref populationOcclusionRaysLastTick);

            if (hard || (outside && (!despawnOutsideView || hidden)))
            {
                KillParticle(i);
                despawnedTotal++;
                live--;
                continue;
            }
            if (front) frontAnimals++; else rearAnimals++;
            if (hidden) hiddenAnimals++; else visibleAnimals++;
            if (canRecycle && hidden) recycleIndices[recycleCount++] = i;
        }
        if (count > 0) populationCursor = (start + Mathf.Max(1, maxPopulationOcclusionRaysPerTick / 2)) % count;
        recyclableAnimals = recycleCount;
        return live;
    }

    private void KillParticle(int index)
    {
        var p = particles[index];
        if (p.remainingLifetime <= 0f) return;
        states[SlotOf(p.randomSeed)].active = false;
        p.remainingLifetime = -1f;
        particles[index] = p;
    }

    private int PrepareSpawn(int live)
    {
        spawnGroundRaysLastTick = spawnOcclusionRaysLastTick = spawnCandidatesLastTick = 0;
        lastSpawnPointCount = 0;
        if (spawnOutsideView && !cameraReady) return 0;
        int free = Mathf.Max(0, capacity - live);
        int maxPossible = Mathf.Min(groupSize, free + recycleCount);
        if (maxPossible <= 0) return 0;
        int rearQuota = Mathf.Max(0, Mathf.CeilToInt(capacity * maxRearSpawnFraction) - rearAnimals);
        bool preferFront = !smartDirectionalSpawn || free == 0 || rearQuota == 0 || Random.value < frontSpawnProbability;
        int budget = maxSpawnOcclusionRaysPerTick;

        for (int attempt = 0; attempt < spawnAttempts && spawnCandidatesLastTick < maxSpawnCandidatesPerTick; attempt++)
        {
            bool front = !smartDirectionalSpawn || preferFront;
            // Apos metade das tentativas, permite tentar o outro setor.
            if (smartDirectionalSpawn && attempt >= Mathf.Max(1, spawnAttempts / 2)) front = !preferFront;
            // Uma segunda regra garante fallback mesmo com budget pequeno.
            if (smartDirectionalSpawn && attempt > 0 && free > 0 && rearQuota > 0 &&
                spawnCandidatesLastTick >= maxSpawnCandidatesPerTick / 2) front = !preferFront;
            if (!front && (free == 0 || rearQuota == 0)) front = true;
            int target = front ? maxPossible : Mathf.Min(groupSize, Mathf.Min(free, rearQuota));
            if (target <= 0) continue;
            float outer = front ? maxSpawnDistance : rearMaxSpawnDistance;
            if (outer < minSpawnDistance) continue;
            float angle = SampleAngle(front);
            Vector3 radial = Quaternion.AngleAxis(angle, Vector3.up) * spawnForward;
            float distance = Mathf.Sqrt(Random.Range(minSpawnDistance * minSpawnDistance, outer * outer));
            Vector3 center = playerPosition + radial * distance;
            Vector3 groupDirection = Quaternion.AngleAxis(Random.Range(0f, 360f), Vector3.up) * Vector3.forward;
            int prepared = 0;
            int samples = Mathf.Max(1, target);
            for (int i = 0; i < samples && prepared < target && spawnCandidatesLastTick < maxSpawnCandidatesPerTick; i++)
            {
                spawnCandidatesLastTick++;
                Vector2 offset = Random.insideUnitCircle * groupRadius;
                Vector3 candidate = center + new Vector3(offset.x, 0f, offset.y);
                if (!ValidSpawnPosition(candidate, front)) continue;
                if (!FindSpawnGround(candidate, out RaycastHit hit)) continue;
                Vector3 position = hit.point + hit.normal * surfaceOffset;
                if (!ValidSpawnPosition(position, front)) continue;
                float size = Random.Range(sizeRange.x, sizeRange.y);
                if (spawnOutsideView && !IsHidden(position, size, ref budget, ref spawnOcclusionRaysLastTick)) continue;
                // Sem teste de overlap, por escolha artistica da fauna terrestre.
                spawnPoints[prepared++] = new SpawnPoint
                {
                    position = position,
                    normal = hit.normal,
                    direction = groupDirection,
                    size = size
                };
            }
            if (prepared == 0) continue;

            // So remove os animais antigos DEPOIS de validar os substitutos.
            int needed = Mathf.Max(0, prepared - free);
            for (int i = 0; i < needed; i++)
            {
                int randomIndex = Random.Range(i, recycleCount);
                int victim = recycleIndices[randomIndex];
                recycleIndices[randomIndex] = recycleIndices[i];
                recycleIndices[i] = victim;
                KillParticle(victim);
                recycledTotal++;
            }
            lastSpawnPointCount = prepared;
            return prepared;
        }
        return 0;
    }

    private float SampleAngle(bool front)
    {
        if (!smartDirectionalSpawn) return Random.Range(-180f, 180f);
        float half = frontSpawnAngle * 0.5f;
        if (front) return Random.Range(-half, half);
        return Random.Range(half, 360f - half);
    }

    private bool ValidSpawnPosition(Vector3 position, bool front)
    {
        Vector3 delta = position - playerPosition;
        delta.y = 0f;
        if (smartDirectionalSpawn && IsFront(delta) != front) return false;
        float max = front ? maxSpawnDistance : rearMaxSpawnDistance;
        return delta.sqrMagnitude >= minSpawnDistance * minSpawnDistance && delta.sqrMagnitude <= max * max;
    }

    private int FindFreeSlot()
    {
        for (int n = 0; n < capacity; n++)
        {
            int slot = (freeCursor + n) % capacity;
            if (!states[slot].active)
            {
                freeCursor = (slot + 1) % capacity;
                return slot;
            }
        }
        return -1;
    }

    private void EmitPrepared(int count, int frame, float now)
    {
        for (int i = 0; i < count; i++)
        {
            if (ps.particleCount >= capacity) break;
            int slot = FindFreeSlot();
            if (slot < 0) break;
            SpawnPoint point = spawnPoints[i];
            uint seed = NewSeed(slot);
            Quaternion rotation = GetRotation(point.direction, point.normal);
            float stagger = Random.Range(0f, farGroundInterval);
            states[slot] = new AnimalState
            {
                active = true,
                seed = seed,
                seenFrame = frame,
                from = point.position,
                to = point.position,
                fromRotation = rotation,
                toRotation = rotation,
                direction = point.direction,
                normal = point.normal,
                segmentStart = now,
                segmentEnd = now + stagger,
                nextProbe = now + stagger,
                phase = Random.Range(0f, 1000f),
                retentionRoll = Random.value,
                fleeing = false
            };
            var emit = new ParticleSystem.EmitParams
            {
                position = point.position,
                velocity = Vector3.zero,
                startSize = point.size,
                startLifetime = ParticleLifetime,
                rotation3D = rotation.eulerAngles,
                randomSeed = seed
            };
            ps.Emit(emit, 1);
            spawnedTotal++;
        }
    }

    private void OnValidate()
    {
        maxAnimals = Mathf.Clamp(maxAnimals, 1, 4096);
        groupSize = Mathf.Clamp(groupSize, 1, maxAnimals);
        groupRadius = Mathf.Max(0f, groupRadius);
        spawnInterval = Mathf.Max(0.05f, spawnInterval);
        minSpawnDistance = Mathf.Max(0f, minSpawnDistance);
        maxSpawnDistance = Mathf.Max(minSpawnDistance + 0.01f, maxSpawnDistance);
        despawnDistance = Mathf.Max(maxSpawnDistance + 0.5f, despawnDistance);
        rearMaxSpawnDistance = Mathf.Clamp(rearMaxSpawnDistance, minSpawnDistance, maxSpawnDistance);
        rearDespawnDistance = Mathf.Clamp(rearDespawnDistance, rearMaxSpawnDistance + 0.5f, despawnDistance);
        rearRecycleDistance = Mathf.Clamp(rearRecycleDistance, 0f, rearDespawnDistance);
        if (hardDespawnDistance > 0f) hardDespawnDistance = Mathf.Max(despawnDistance + 1f, hardDespawnDistance);
        frontSpawnAngle = Mathf.Clamp(frontSpawnAngle, 30f, 180f);
        spawnAttempts = Mathf.Max(1, spawnAttempts);
        rayHeight = Mathf.Max(0.01f, rayHeight);
        rayDistance = Mathf.Max(0.01f, rayDistance);
        surfaceOffset = Mathf.Max(0f, surfaceOffset);
        maxStepHeight = Mathf.Max(0.01f, maxStepHeight);
        maxSlope = Mathf.Clamp(maxSlope, 0f, 89f);
        sizeRange.x = Mathf.Max(0.01f, sizeRange.x);
        sizeRange.y = Mathf.Max(sizeRange.x, sizeRange.y);
        walkSpeed = Mathf.Max(0f, walkSpeed);
        fleeSpeed = Mathf.Max(0f, fleeSpeed);
        fleeRadius = Mathf.Max(0f, fleeRadius);
        wanderSpeed = Mathf.Max(0f, wanderSpeed);
        nearGroundInterval = Mathf.Max(0.02f, nearGroundInterval);
        farGroundInterval = Mathf.Max(nearGroundInterval, farGroundInterval);
        nearGroundDistance = Mathf.Max(0f, nearGroundDistance);
        maxGroundChecksPerFrame = Mathf.Max(1, maxGroundChecksPerFrame);
        populationCheckInterval = Mathf.Max(0.05f, populationCheckInterval);
        maxSpawnCandidatesPerTick = Mathf.Max(1, maxSpawnCandidatesPerTick);
        maxSpawnOcclusionRaysPerTick = Mathf.Max(1, maxSpawnOcclusionRaysPerTick);
        maxPopulationOcclusionRaysPerTick = Mathf.Max(1, maxPopulationOcclusionRaysPerTick);
        visibilityPadding = Mathf.Max(0f, visibilityPadding);
        occlusionSafetyMargin = Mathf.Max(0f, occlusionSafetyMargin);
    }

    private void OnDrawGizmosSelected()
    {
        if (!showGizmos || player == null) return;
        Vector3 center = player.position + Vector3.up * 0.05f;
        Transform reference = directionReference != null ? directionReference : player;
        Vector3 forward = Application.isPlaying ? spawnForward : reference.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < Epsilon) forward = Vector3.forward;
        forward.Normalize();
        float half = frontSpawnAngle * 0.5f;
        DrawArc(center, forward, minSpawnDistance, 0f, 360f, Color.yellow);
        DrawArc(center, forward, fleeRadius, 0f, 360f, Color.red);
        if (smartDirectionalSpawn)
        {
            DrawSector(center, forward, maxSpawnDistance, -half, half, Color.green);
            DrawSector(center, forward, rearMaxSpawnDistance, half, 360f - half, new Color(0.7f, 0.4f, 1f));
            DrawSector(center, forward, despawnDistance, -half, half, Color.cyan);
            DrawSector(center, forward, rearDespawnDistance, half, 360f - half, new Color(1f, 0.55f, 0f));
            DrawArc(center, forward, rearRecycleDistance, half, 360f - half, new Color(0.7f, 0.7f, 0.7f));
        }
        else
        {
            DrawArc(center, forward, maxSpawnDistance, 0f, 360f, Color.green);
            DrawArc(center, forward, despawnDistance, 0f, 360f, Color.cyan);
        }
        if (hardDespawnDistance > 0f)
            DrawArc(center, forward, hardDespawnDistance, 0f, 360f, new Color(1f, 0.2f, 0.2f));
        Gizmos.color = Color.white;
        Gizmos.DrawLine(center, center + forward * Mathf.Max(1f, minSpawnDistance * 0.7f));
        if (showSpawnPoints && Application.isPlaying && spawnPoints != null)
        {
            Gizmos.color = Color.green;
            for (int i = 0; i < lastSpawnPointCount; i++) Gizmos.DrawWireSphere(spawnPoints[i].position, 0.2f);
        }
#if UNITY_EDITOR
        UnityEditor.Handles.Label(center + forward * maxSpawnDistance, "Spawn frente");
        if (smartDirectionalSpawn)
            UnityEditor.Handles.Label(center - forward * rearMaxSpawnDistance, "Spawn traseiro/lateral");
        UnityEditor.Handles.Label(center + forward * despawnDistance, "Despawn frente");
#endif
    }

    private static void DrawSector(Vector3 center, Vector3 forward, float radius, float a, float b, Color color)
    {
        DrawArc(center, forward, radius, a, b, color);
        Gizmos.color = color;
        Gizmos.DrawLine(center, center + Quaternion.AngleAxis(a, Vector3.up) * forward * radius);
        Gizmos.DrawLine(center, center + Quaternion.AngleAxis(b, Vector3.up) * forward * radius);
    }

    private static void DrawArc(Vector3 center, Vector3 forward, float radius, float a, float b, Color color)
    {
        if (radius <= 0f) return;
        Gizmos.color = color;
        int steps = Mathf.Max(4, Mathf.CeilToInt(Mathf.Abs(b - a) / 7.5f));
        Vector3 previous = center + Quaternion.AngleAxis(a, Vector3.up) * forward * radius;
        for (int i = 1; i <= steps; i++)
        {
            Vector3 next = center + Quaternion.AngleAxis(Mathf.Lerp(a, b, (float)i / steps), Vector3.up) * forward * radius;
            Gizmos.DrawLine(previous, next);
            previous = next;
        }
    }
}
