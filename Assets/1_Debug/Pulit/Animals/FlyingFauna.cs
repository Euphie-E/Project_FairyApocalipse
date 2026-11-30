using System;
using UnityEngine;
using Unity.Profiling;
using Random = UnityEngine.Random;

// Flying Fauna V3 - Directional Smart Streaming
[DefaultExecutionOrder(1100)]
[RequireComponent(typeof(ParticleSystem))]
[DisallowMultipleComponent]
public class FlyingFauna : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private Transform player;
    [SerializeField] private Camera playerCamera;

    [Header("Populacao")]
    [Min(1)][SerializeField] private int maxAnimals = 50;
    [Min(1)][SerializeField] private int groupSize = 8;
    [Min(0)][SerializeField] private float groupRadius = 3f;
    [Min(0.05f)][SerializeField] private float spawnInterval = 1f;
    [Min(0)][SerializeField] private float minSpawnDistance = 10f;
    [Min(0)][SerializeField] private float maxSpawnDistance = 30f;
    [Min(0)][SerializeField] private float despawnDistance = 50f;

    [Header("Smart Spawn e Despawn")]
    [SerializeField] private bool spawnOutsideView = true;
    [SerializeField] private bool despawnOutsideView = true;
    [Min(0)][SerializeField] private float visibilityPadding = 1f;
    [Min(1)][SerializeField] private int spawnAttempts = 8;
    [Tooltip("Zero desativa. Permite spawn frontal visivel acima desta distancia, util em areas abertas.")]
    [Min(0)][SerializeField] private float allowVisibleFrontBeyond = 0f;

    [Header("Spawn Direcional")]
    [SerializeField] private bool smartDirectionalSpawn = true;
    [SerializeField] private Transform directionReference;
    [SerializeField] private bool useMovementDirection = true;
    [Min(0)][SerializeField] private float minMovementSpeed = 0.15f;
    [Range(0f, 1f)][SerializeField] private float frontSpawnProbability = 0.8f;
    [Range(30f, 180f)][SerializeField] private float frontSpawnAngle = 160f;
    [Min(0)][SerializeField] private float rearMaxSpawnDistance = 18f;
    [Min(0)][SerializeField] private float rearDespawnDistance = 30f;

    [Header("Oclusao")]
    [SerializeField] private bool checkOcclusion = true;
    [Tooltip("Somente layers com colliders que representam obstaculos visualmente opacos.")]
    [SerializeField] private LayerMask occlusionMask;
    [Min(0)][SerializeField] private float occlusionSafetyMargin = 0.15f;
    [SerializeField] private bool useTwoOcclusionSamples = true;

    [Header("Validacao do Spawn")]
    [SerializeField] private bool checkSpawnOverlap = true;
    [Tooltip("Se vazio, utiliza Occlusion Mask. Exclua player e triggers.")]
    [SerializeField] private LayerMask spawnObstacleMask;
    [Min(0.001f)][SerializeField] private float spawnClearance = 0.15f;
    [Tooltip("Opcional: ajusta a altura do bando ao solo encontrado por um Raycast no centro do spawn.")]
    [SerializeField] private bool useGroundHeightAtSpawn = false;
    [SerializeField] private LayerMask groundMask;
    [Min(0.1f)][SerializeField] private float groundProbeAbovePlayer = 10f;
    [Min(0.1f)][SerializeField] private float groundProbeBelowPlayer = 30f;
    [SerializeField] private bool requireGroundAtSpawn = false;

    [Header("Reciclagem")]
    [SerializeField] private bool recycleHiddenAnimals = true;
    [Min(0)][SerializeField] private float rearRecycleDistance = 14f;
    [Range(0f, 1f)][SerializeField] private float rearRetention = 0.3f;
    [Range(0f, 1f)][SerializeField] private float maxRearSpawnFraction = 0.35f;
    [Tooltip("Zero desativa. Limite absoluto 3D, remove mesmo se visivel.")]
    [Min(0)][SerializeField] private float hardDespawnDistance = 0f;
    [Tooltip("Zero desativa. Limite vertical suave, respeita a regra de visibilidade.")]
    [Min(0)][SerializeField] private float verticalDespawnDistance = 0f;

    [Header("Altura relativa ao Player no Spawn")]
    [SerializeField] private float minHeight = 2f;
    [SerializeField] private float maxHeight = 6f;
    [Min(0)][SerializeField] private float heightVariation = 1f;

    [Header("Movimentacao")]
    [Min(0)][SerializeField] private float flySpeed = 1f;
    [Min(0.01f)][SerializeField] private float acceleration = 3f;
    [Min(0)][SerializeField] private float wanderSpeed = 0.5f;
    [Min(0)][SerializeField] private float wanderStrength = 0.5f;
    [Min(0)][SerializeField] private float verticalSpeed = 1f;
    [Min(0)][SerializeField] private float verticalStrength = 1f;

    [Header("Bandos")]
    [Min(0)][SerializeField] private float cohesion = 0.8f;
    [Min(0.1f)][SerializeField] private float preferredGroupRadius = 3f;
    [Tooltip("Distribui os animais em alvos individuais estaveis, sem comparar todos entre si.")]
    [Range(0f, 1f)][SerializeField] private float formationSpread = 0.65f;

    [Header("Fuga do Jogador")]
    [SerializeField] private bool fleeFromPlayer = false;
    [Min(0)][SerializeField] private float fleeRadius = 4f;
    [Min(0)][SerializeField] private float fleeSpeed = 4f;

    [Header("Visual")]
    [SerializeField] private Vector2 sizeRange = new Vector2(0.08f, 0.15f);
    [ColorUsage(true, true)][SerializeField] private Color baseColor = Color.white;

    [Header("Pulsacao")]
    [SerializeField] private bool pulseEnabled = false;
    [Min(0)][SerializeField] private float pulseSpeed = 1.5f;
    [Range(0f, 1f)][SerializeField] private float minBrightness = 0.1f;

    [Header("Performance")]
    [SerializeField] private bool staggerUpdates = true;
    [Tooltip("Zero atualiza a direcao a cada frame. O Particle System integra a velocidade continuamente.")]
    [Min(0)][SerializeField] private float steeringInterval = 0.05f;
    [Min(0.05f)][SerializeField] private float populationCheckInterval = 0.25f;
    [Min(1)][SerializeField] private int maxSpawnCandidatesPerTick = 32;
    [Min(1)][SerializeField] private int maxSpawnOcclusionRaysPerTick = 32;
    [Min(1)][SerializeField] private int maxPopulationOcclusionRaysPerTick = 16;
    [Min(1)][SerializeField] private int maxSpawnOverlapChecksPerTick = 24;
    [Min(1)][SerializeField] private int maxSpawnGroundRaysPerTick = 8;

    [Header("Debug")]
    [SerializeField] private bool showGizmos = true;
    [SerializeField] private bool showSpawnPoints = false;
    [SerializeField] private int activeAnimals;
    [SerializeField] private int activeGroups;
    [Tooltip("Estimativa nos ticks de populacao; oclusao apenas para candidatos a remocao.")]
    [SerializeField] private int visibleAnimals;
    [SerializeField] private int hiddenAnimals;
    [SerializeField] private int frontAnimals;
    [SerializeField] private int rearAnimals;
    [SerializeField] private int recyclableAnimals;
    [SerializeField] private int recycledTotal;
    [SerializeField] private int despawnedTotal;
    [SerializeField] private int spawnedTotal;
    [SerializeField] private int spawnCandidatesLastTick;
    [SerializeField] private int spawnOcclusionRaysLastTick;
    [SerializeField] private int populationOcclusionRaysLastTick;
    [SerializeField] private int spawnOverlapChecksLastTick;
    [SerializeField] private int spawnGroundRaysLastTick;
    [SerializeField] private int blockedSpawnPointsLastTick;

    private const float Lifetime = 3600f;
    private const float Epsilon = 0.00001f;
    private const float TwoPi = Mathf.PI * 2f;
    private static readonly ProfilerMarker FrameMarker = new ProfilerMarker("FlyingFauna.Frame");
    private static readonly ProfilerMarker GroupsMarker = new ProfilerMarker("FlyingFauna.Groups");
    private static readonly ProfilerMarker MotionMarker = new ProfilerMarker("FlyingFauna.Motion");
    private static readonly ProfilerMarker PopulationMarker = new ProfilerMarker("FlyingFauna.Population");
    private static readonly ProfilerMarker SpawnMarker = new ProfilerMarker("FlyingFauna.Spawn");

    private struct FlightGroup
    {
        public int count;
        public Vector3 center;
        public float heading;
        public float altitude;
        public Vector3 forward;
    }

    private struct SpawnPoint
    {
        public Vector3 position;
        public float size;
    }

    private ParticleSystem ps;
    private ParticleSystem.Particle[] particles;
    private FlightGroup[] groups;
    private int[] recycleIndices;
    private SpawnPoint[] spawnPoints;
    private readonly Plane[] cameraPlanes = new Plane[6];
    private int capacity, recycleCount, populationCursor, groupCursor;
    private int pendingGroup, lastSpawnPointCount;
    private float pendingHeading, pendingAltitude;
    private bool cameraReady, hasPreviousPosition;
    private Vector3 cameraPosition, previousPlayerPosition, playerPosition;
    private Vector3 spawnForward = Vector3.forward;
    private float frontCos, nextPopulation, nextSpawn, nextSteering, lastSteering;

    private void Awake()
    {
        OnValidate();
        ps = GetComponent<ParticleSystem>();
        capacity = Mathf.Clamp(maxAnimals, 1, 1000);
        particles = new ParticleSystem.Particle[capacity];
        groups = new FlightGroup[capacity];
        recycleIndices = new int[capacity];
        spawnPoints = new SpawnPoint[capacity];
        if (playerCamera == null) playerCamera = Camera.main;
        ConfigureParticleSystem();
    }

    private void OnEnable()
    {
        if (ps != null) ResetPopulation();
    }

    private void OnDisable()
    {
        if (ps != null) ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        activeAnimals = activeGroups = visibleAnimals = hiddenAnimals = 0;
        frontAnimals = rearAnimals = recyclableAnimals = 0;
    }

    // Opcional: chamar apos teleporte, respawn ou mudanca de timeline.
    public void ResetPopulation()
    {
        if (ps == null || groups == null) return;
        Array.Clear(groups, 0, groups.Length);
        ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (isActiveAndEnabled) ps.Play(false);
        hasPreviousPosition = false;
        populationCursor = groupCursor = recycleCount = lastSpawnPointCount = 0;
        float now = Time.time;
        lastSteering = now;
        // Evita que quatro especies habilitadas juntas consultem a fisica no mesmo tick.
        nextPopulation = now + (staggerUpdates ? Random.Range(0f, populationCheckInterval) : 0f);
        nextSpawn = now + (staggerUpdates ? Random.Range(0f, Mathf.Min(0.25f, spawnInterval)) : 0f);
        nextSteering = now + (staggerUpdates ? Random.Range(0f, steeringInterval) : 0f);
        activeAnimals = activeGroups = visibleAnimals = hiddenAnimals = 0;
        frontAnimals = rearAnimals = recyclableAnimals = 0;
        recycledTotal = despawnedTotal = spawnedTotal = 0;
        spawnCandidatesLastTick = spawnOcclusionRaysLastTick = populationOcclusionRaysLastTick = 0;
        spawnOverlapChecksLastTick = spawnGroundRaysLastTick = blockedSpawnPointsLastTick = 0;
    }

    private void ConfigureParticleSystem()
    {
        var main = ps.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = capacity;
        main.startLifetime = Lifetime;
        main.startSpeed = 0f;
        main.startRotation3D = false;
        main.gravityModifier = 0f;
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
        var inherit = ps.inheritVelocity; inherit.enabled = false;
        var external = ps.externalForces; external.enabled = false;
        var collision = ps.collision; collision.enabled = false;
        var rotation = ps.rotationOverLifetime; rotation.enabled = false;
        var rotationSpeed = ps.rotationBySpeed; rotationSpeed.enabled = false;
        // Renderer, Material, Texture Sheet Animation e sprites permanecem intactos.
    }

    private void LateUpdate()
    {
        if (ps == null || player == null || Time.deltaTime <= 0f) return;
        using (FrameMarker.Auto())
        {
            float now = Time.time;
            playerPosition = player.position;
            UpdateDirection(Time.deltaTime);
            bool steer = now >= nextSteering;
            bool spawn = now >= nextSpawn;
            bool population = spawn || now >= nextPopulation;
            if (!steer && !population) return;
            int count = ps.GetParticles(particles);
            int live;
            using (GroupsMarker.Auto()) live = CalculateGroups(count, now);
            if (steer)
            {
                float dt = Mathf.Clamp(now - lastSteering, 0f, 0.25f);
                if (dt <= 0f) dt = Time.deltaTime;
                lastSteering = now;
                nextSteering = now + steeringInterval;
                using (MotionMarker.Auto()) UpdateMotion(count, now, dt);
            }
            int pending = 0;
            if (population)
            {
                nextPopulation = now + populationCheckInterval;
                frontCos = Mathf.Cos(frontSpawnAngle * 0.5f * Mathf.Deg2Rad);
                UpdateCameraPlanes();
                using (PopulationMarker.Auto()) live = ScanPopulation(count, live);
                if (spawn)
                {
                    nextSpawn = now + spawnInterval;
                    using (SpawnMarker.Auto()) pending = PrepareSpawn(live);
                }
            }
            // Uma unica escrita por tick; a Unity integra velocidade entre ticks.
            if (count > 0) ps.SetParticles(particles, count);
            if (pending > 0)
                using (SpawnMarker.Auto()) EmitPrepared(pending);
            activeAnimals = ps.particleCount;
            activeGroups = 0;
            for (int i = 0; i < capacity; i++) if (groups[i].count > 0) activeGroups++;
        }
    }

    private void UpdateDirection(float dt)
    {
        Transform reference = directionReference != null ? directionReference : player;
        Vector3 forward = reference.forward; forward.y = 0f;
        if (useMovementDirection && hasPreviousPosition)
        {
            Vector3 movement = playerPosition - previousPlayerPosition; movement.y = 0f;
            float threshold = minMovementSpeed * dt;
            if (movement.sqrMagnitude > threshold * threshold && movement.sqrMagnitude < 100f)
                forward = movement;
        }
        if (forward.sqrMagnitude > Epsilon) spawnForward = forward.normalized;
        previousPlayerPosition = playerPosition;
        hasPreviousPosition = true;
    }

    private int GroupOf(uint seed) => (int)(seed % (uint)capacity);
    private uint NewSeed(int group)
    {
        return (uint)Random.Range(1, 1000000) * (uint)capacity + (uint)group;
    }

    private static float Hash01(uint value)
    {
        unchecked
        {
            value ^= value >> 16; value *= 0x7feb352du;
            value ^= value >> 15; value *= 0x846ca68bu;
            value ^= value >> 16;
            return (value & 0x00ffffffu) / 16777216f;
        }
    }

    private int CalculateGroups(int count, float now)
    {
        int live = 0;
        for (int i = 0; i < capacity; i++)
        {
            groups[i].count = 0;
            groups[i].center = Vector3.zero;
        }
        for (int i = 0; i < count; i++)
        {
            var p = particles[i];
            if (p.remainingLifetime <= 0f || p.randomSeed == 0u) continue;
            int g = GroupOf(p.randomSeed);
            groups[g].count++;
            groups[g].center += p.position;
            live++;
        }
        for (int i = 0; i < capacity; i++)
        {
            ref FlightGroup g = ref groups[i];
            if (g.count == 0) continue;
            g.center /= g.count;
            float a = g.heading + Mathf.Sin(now * wanderSpeed + i * 1.37f) * wanderStrength;
            g.forward = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
        }
        return live;
    }

    private void UpdateMotion(int count, float now, float dt)
    {
        float fleeSqr = fleeRadius * fleeRadius;
        float step = acceleration * dt;
        float inverseRadius = 1f / Mathf.Max(0.1f, preferredGroupRadius);
        Color32 defaultColor = baseColor;
        for (int i = 0; i < count; i++)
        {
            var p = particles[i];
            if (p.remainingLifetime <= 0f || p.randomSeed == 0u) continue;
            FlightGroup group = groups[GroupOf(p.randomSeed)];
            float phase = Hash01(p.randomSeed) * TwoPi;
            float individual = Mathf.Sin(now * wanderSpeed * 1.7f + phase) * wanderStrength * 0.35f;
            float c = Mathf.Cos(individual), s = Mathf.Sin(individual);
            Vector3 f = group.forward;
            Vector3 direction = new Vector3(f.x * c - f.z * s, 0f, f.x * s + f.z * c);
            if (cohesion > 0f && group.count > 1)
            {
                Vector3 toCenter = group.center - p.position; toCenter.y = 0f;
                if (formationSpread > 0f)
                {
                    Vector3 right = new Vector3(-f.z, 0f, f.x);
                    float x = Mathf.Cos(phase), z = Mathf.Sin(phase);
                    float r = Mathf.Sqrt(Hash01(p.randomSeed ^ 0x9e3779b9u)) * preferredGroupRadius * formationSpread;
                    toCenter += (right * x + f * z) * r;
                }
                direction += Vector3.ClampMagnitude(toCenter * inverseRadius, 1f) * cohesion;
            }
            if (direction.sqrMagnitude < Epsilon) direction = f;
            direction.Normalize();
            float speed = flySpeed * Mathf.Lerp(0.85f, 1.15f, Hash01(p.randomSeed ^ 0x85ebca6bu));
            Vector3 away = p.position - playerPosition;
            if (fleeFromPlayer && away.sqrMagnitude < fleeSqr)
            {
                away.y = 0f;
                if (away.sqrMagnitude > Epsilon) direction = (away.normalized + direction * 0.25f).normalized;
                speed = fleeSpeed;
            }
            float targetHeight = group.altitude + Mathf.Sin(now * verticalSpeed + phase) * heightVariation;
            float vertical = Mathf.Clamp((targetHeight - p.position.y) * verticalStrength, -flySpeed, flySpeed);
            Vector3 desired = direction * speed + Vector3.up * vertical;
            p.velocity = Vector3.MoveTowards(p.velocity, desired, step);
            if (p.remainingLifetime < 2f) p.remainingLifetime = Lifetime;
            if (pulseEnabled)
            {
                float pulse = Mathf.Sin(now * pulseSpeed * TwoPi + phase) * 0.5f + 0.5f;
                Color color = baseColor; color.a *= Mathf.Lerp(minBrightness, 1f, pulse * pulse);
                p.startColor = color;
            }
            else p.startColor = defaultColor;
            particles[i] = p;
        }
    }

    private bool IsFront(Vector3 delta)
    {
        if (!smartDirectionalSpawn) return true;
        delta.y = 0f;
        float sqr = delta.sqrMagnitude;
        return sqr < Epsilon || Vector3.Dot(spawnForward, delta) >= frontCos * Mathf.Sqrt(sqr);
    }

    private void UpdateCameraPlanes()
    {
        if (playerCamera == null) playerCamera = Camera.main;
        cameraReady = playerCamera != null && playerCamera.isActiveAndEnabled;
        if (!cameraReady) return;
        cameraPosition = playerCamera.transform.position;
        GeometryUtility.CalculateFrustumPlanes(playerCamera, cameraPlanes);
    }

    private bool IsInsideCamera(Vector3 position, float size)
    {
        if (!cameraReady) return true;
        float extent = Mathf.Max(0.01f, size) * 0.75f + visibilityPadding;
        return GeometryUtility.TestPlanesAABB(cameraPlanes, new Bounds(position, Vector3.one * extent * 2f));
    }

    private bool IsHidden(Vector3 position, float size, ref int budget, ref int used)
    {
        if (!cameraReady) return false;
        if (!IsInsideCamera(position, size)) return true;
        if (!checkOcclusion || occlusionMask.value == 0 || budget <= 0) return false;
        if (!RayBlocked(position, ref budget, ref used)) return false;
        if (!useTwoOcclusionSamples) return true;
        // Segundo ponto evita aceitar uma oclusao parcial de um sprite maior.
        return RayBlocked(position + Vector3.up * Mathf.Max(0.01f, size * 0.45f), ref budget, ref used);
    }

    private bool RayBlocked(Vector3 target, ref int budget, ref int used)
    {
        if (budget <= 0) return false;
        Vector3 delta = target - cameraPosition;
        float length = delta.magnitude;
        float range = length - occlusionSafetyMargin;
        if (range <= 0.001f) return false;
        budget--; used++;
        return Physics.Raycast(cameraPosition, delta / length, range, occlusionMask, QueryTriggerInteraction.Ignore);
    }

    private int ScanPopulation(int count, int live)
    {
        recycleCount = 0;
        frontAnimals = rearAnimals = visibleAnimals = hiddenAnimals = 0;
        populationOcclusionRaysLastTick = 0;
        int budget = maxPopulationOcclusionRaysPerTick;
        int start = count == 0 ? 0 : populationCursor % count;
        float recycleSqr = rearRecycleDistance * rearRecycleDistance;
        for (int n = 0; n < count; n++)
        {
            int i = (start + n) % count;
            var p = particles[i];
            if (p.remainingLifetime <= 0f) continue;
            if (p.randomSeed == 0u) { p.remainingLifetime = -1f; particles[i] = p; continue; }
            Vector3 delta = p.position - playerPosition;
            bool front = IsFront(delta);
            float radius = front ? despawnDistance : rearDespawnDistance;
            float horizontalSqr = delta.x * delta.x + delta.z * delta.z;
            bool outside = horizontalSqr >= radius * radius ||
                (verticalDespawnDistance > 0f && Mathf.Abs(delta.y) >= verticalDespawnDistance);
            bool hard = hardDespawnDistance > 0f && delta.sqrMagnitude >= hardDespawnDistance * hardDespawnDistance;
            bool canRecycle = recycleHiddenAnimals && smartDirectionalSpawn && !front &&
                horizontalSqr >= recycleSqr && Hash01(p.randomSeed ^ 0x27d4eb2du) >= rearRetention;
            bool hidden = cameraReady && !IsInsideCamera(p.position, p.startSize);
            if (!hidden && !hard && (outside || canRecycle))
                hidden = IsHidden(p.position, p.startSize, ref budget, ref populationOcclusionRaysLastTick);
            if (hard || (outside && (!despawnOutsideView || hidden)))
            {
                KillParticle(i); despawnedTotal++; live--; continue;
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
        int g = GroupOf(p.randomSeed);
        groups[g].count = Mathf.Max(0, groups[g].count - 1);
        p.remainingLifetime = -1f;
        particles[index] = p;
    }

    private int FindAvailableGroup()
    {
        for (int n = 0; n < capacity; n++)
        {
            int i = (groupCursor + n) % capacity;
            if (groups[i].count != 0) continue;
            groupCursor = (i + 1) % capacity;
            return i;
        }
        return -1;
    }

    private float SampleAngle(bool front)
    {
        if (!smartDirectionalSpawn) return Random.Range(-180f, 180f);
        float half = frontSpawnAngle * 0.5f;
        if (front) return Random.Range(-half, half);
        float a = Random.Range(half, 180f);
        return Random.value < 0.5f ? -a : a;
    }

    private bool ValidSpawnPosition(Vector3 position, bool front)
    {
        Vector3 delta = position - playerPosition; delta.y = 0f;
        float max = front ? maxSpawnDistance : rearMaxSpawnDistance;
        float sqr = delta.sqrMagnitude;
        return sqr >= minSpawnDistance * minSpawnDistance && sqr <= max * max && IsFront(delta) == front;
    }

    private bool TryGetBaseHeight(Vector3 center, out float height)
    {
        height = playerPosition.y;
        if (!useGroundHeightAtSpawn) return true;
        if (groundMask.value == 0 || spawnGroundRaysLastTick >= maxSpawnGroundRaysPerTick)
            return !requireGroundAtSpawn;
        spawnGroundRaysLastTick++;
        Vector3 origin = center; origin.y = playerPosition.y + groundProbeAbovePlayer;
        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit,
            groundProbeAbovePlayer + groundProbeBelowPlayer, groundMask, QueryTriggerInteraction.Ignore))
        {
            height = hit.point.y; return true;
        }
        return !requireGroundAtSpawn;
    }

    private bool IsSpawnClear(Vector3 position, float size)
    {
        if (!checkSpawnOverlap) return true;
        int mask = spawnObstacleMask.value != 0 ? spawnObstacleMask.value : occlusionMask.value;
        // Sem mask configurada, bloqueia por seguranca; Start orienta o usuario.
        if (mask == 0) return false;
        if (spawnOverlapChecksLastTick >= maxSpawnOverlapChecksPerTick) return false;
        spawnOverlapChecksLastTick++;
        float radius = Mathf.Max(spawnClearance, size * 0.71f);
        bool blocked = Physics.CheckSphere(position, radius, mask, QueryTriggerInteraction.Ignore);
        if (blocked) blockedSpawnPointsLastTick++;
        return !blocked;
    }

    private int PrepareSpawn(int live)
    {
        spawnCandidatesLastTick = spawnOcclusionRaysLastTick = spawnOverlapChecksLastTick = 0;
        spawnGroundRaysLastTick = blockedSpawnPointsLastTick = lastSpawnPointCount = 0;
        pendingGroup = -1;
        if (spawnOutsideView && !cameraReady) return 0;
        int free = Mathf.Max(0, capacity - live);
        int maximum = Mathf.Min(groupSize, free + recycleCount);
        if (maximum <= 0) return 0;
        int rearQuota = Mathf.Max(0, Mathf.CeilToInt(capacity * maxRearSpawnFraction) - rearAnimals);
        bool preferFront = !smartDirectionalSpawn || free == 0 || rearQuota == 0 || Random.value < frontSpawnProbability;
        int budget = maxSpawnOcclusionRaysPerTick;
        for (int attempt = 0; attempt < spawnAttempts && spawnCandidatesLastTick < maxSpawnCandidatesPerTick; attempt++)
        {
            bool front = !smartDirectionalSpawn || preferFront;
            if (smartDirectionalSpawn && attempt > 0 && (attempt >= Mathf.Max(1, spawnAttempts / 2) ||
                spawnCandidatesLastTick >= maxSpawnCandidatesPerTick / 2)) front = !preferFront;
            if (!front && (free == 0 || rearQuota == 0)) front = true;
            int target = front ? maximum : Mathf.Min(groupSize, Mathf.Min(free, rearQuota));
            if (target <= 0) continue;
            float outer = front ? maxSpawnDistance : rearMaxSpawnDistance;
            if (outer < minSpawnDistance) continue;
            Vector3 radial = Quaternion.AngleAxis(SampleAngle(front), Vector3.up) * spawnForward;
            float distance = Mathf.Sqrt(Random.Range(minSpawnDistance * minSpawnDistance, outer * outer));
            Vector3 center = playerPosition + radial * distance;
            if (!TryGetBaseHeight(center, out float height)) continue;
            // A altitude central e mantida durante a vida do bando, sem seguir o jogador verticalmente.
            center.y = height + Random.Range(minHeight, maxHeight);
            int prepared = 0;
            int samples = Mathf.Min(target, Mathf.Max(1, maxSpawnCandidatesPerTick / 2));
            for (int i = 0; i < samples && spawnCandidatesLastTick < maxSpawnCandidatesPerTick; i++)
            {
                spawnCandidatesLastTick++;
                Vector2 offset = Random.insideUnitCircle * groupRadius;
                Vector3 position = center + new Vector3(offset.x, Random.Range(-heightVariation, heightVariation), offset.y);
                // Mantem o spawn dentro da faixa de alturas configurada.
                position.y = Mathf.Clamp(position.y, height + minHeight, height + maxHeight);
                if (!ValidSpawnPosition(position, front)) continue;
                float size = Random.Range(sizeRange.x, sizeRange.y);
                float dx = position.x - playerPosition.x, dz = position.z - playerPosition.z;
                bool allowVisible = front && allowVisibleFrontBeyond > 0f &&
                    dx * dx + dz * dz >= allowVisibleFrontBeyond * allowVisibleFrontBeyond;
                if (spawnOutsideView && !allowVisible && !IsHidden(position, size, ref budget, ref spawnOcclusionRaysLastTick)) continue;
                if (!IsSpawnClear(position, size)) continue;
                spawnPoints[prepared++] = new SpawnPoint { position = position, size = size };
            }
            if (prepared == 0) continue;
            // Reciclagem somente apos validar os substitutos. Nunca recicla para spawn traseiro.
            int needed = Mathf.Max(0, prepared - free);
            for (int i = 0; i < needed; i++)
            {
                // Sorteio sem reposicao: nao favorece sempre a mesma ordem do buffer.
                int chosen = Random.Range(i, recycleCount);
                int tmp = recycleIndices[i]; recycleIndices[i] = recycleIndices[chosen]; recycleIndices[chosen] = tmp;
                KillParticle(recycleIndices[i]); recycledTotal++;
            }
            pendingGroup = FindAvailableGroup();
            // Com um slot por animal, existe um grupo livre apos reservar as vagas.
            if (pendingGroup < 0) return 0;
            pendingHeading = Random.Range(0f, TwoPi);
            pendingAltitude = center.y;
            lastSpawnPointCount = prepared;
            return prepared;
        }
        return 0;
    }

    private void EmitPrepared(int count)
    {
        if (pendingGroup < 0) return;
        Vector3 direction = new Vector3(Mathf.Cos(pendingHeading), 0f, Mathf.Sin(pendingHeading));
        int emitted = 0;
        Vector3 sum = Vector3.zero;
        for (int i = 0; i < count; i++)
        {
            if (ps.particleCount >= capacity) break;
            SpawnPoint point = spawnPoints[i];
            var emit = new ParticleSystem.EmitParams
            {
                position = point.position,
                velocity = direction * flySpeed * Random.Range(0.85f, 1.15f),
                startSize = point.size,
                startLifetime = Lifetime,
                rotation = 0f,
                startColor = baseColor,
                randomSeed = NewSeed(pendingGroup)
            };
            ps.Emit(emit, 1);
            sum += point.position;
            emitted++;
        }
        groups[pendingGroup] = new FlightGroup
        {
            count = emitted,
            center = emitted > 0 ? sum / emitted : Vector3.zero,
            heading = pendingHeading,
            altitude = pendingAltitude,
            forward = direction
        };
        spawnedTotal += emitted;
    }

    private void Start()
    {
        if (checkSpawnOverlap && spawnObstacleMask.value == 0 && occlusionMask.value == 0)
            Debug.LogWarning("FlyingFauna: configure Spawn Obstacle Mask ou Occlusion Mask para permitir spawn seguro.", this);
        if (useGroundHeightAtSpawn && requireGroundAtSpawn && groundMask.value == 0)
            Debug.LogWarning("FlyingFauna: Ground Mask vazio com Require Ground At Spawn ativo.", this);
    }

    private void OnValidate()
    {
        maxAnimals = Mathf.Clamp(maxAnimals, 1, 1000);
        groupSize = Mathf.Clamp(groupSize, 1, maxAnimals);
        minSpawnDistance = Mathf.Max(0f, minSpawnDistance);
        maxSpawnDistance = Mathf.Max(minSpawnDistance, maxSpawnDistance);
        rearMaxSpawnDistance = Mathf.Clamp(rearMaxSpawnDistance, minSpawnDistance, maxSpawnDistance);
        despawnDistance = Mathf.Max(maxSpawnDistance + 1f, despawnDistance);
        rearDespawnDistance = Mathf.Clamp(rearDespawnDistance, rearMaxSpawnDistance + 1f, despawnDistance);
        rearRecycleDistance = Mathf.Max(0f, rearRecycleDistance);
        minHeight = Mathf.Min(minHeight, maxHeight);
        maxHeight = Mathf.Max(minHeight, maxHeight);
        sizeRange.x = Mathf.Max(0.001f, sizeRange.x);
        sizeRange.y = Mathf.Max(sizeRange.x, sizeRange.y);
        spawnInterval = Mathf.Max(0.05f, spawnInterval);
        populationCheckInterval = Mathf.Max(0.05f, populationCheckInterval);
        steeringInterval = Mathf.Max(0f, steeringInterval);
        spawnAttempts = Mathf.Max(1, spawnAttempts);
        maxSpawnCandidatesPerTick = Mathf.Max(1, maxSpawnCandidatesPerTick);
        maxSpawnOcclusionRaysPerTick = Mathf.Max(1, maxSpawnOcclusionRaysPerTick);
        maxPopulationOcclusionRaysPerTick = Mathf.Max(1, maxPopulationOcclusionRaysPerTick);
        maxSpawnOverlapChecksPerTick = Mathf.Max(1, maxSpawnOverlapChecksPerTick);
        maxSpawnGroundRaysPerTick = Mathf.Max(1, maxSpawnGroundRaysPerTick);
    }

    private void OnDrawGizmosSelected()
    {
        if (!showGizmos || player == null) return;
        Vector3 forward = Application.isPlaying && hasPreviousPosition ? spawnForward :
            (directionReference != null ? directionReference.forward : player.forward);
        forward.y = 0f;
        if (forward.sqrMagnitude < Epsilon) forward = Vector3.forward;
        forward.Normalize();
        Vector3 origin = player.position;
        float half = smartDirectionalSpawn ? frontSpawnAngle * 0.5f : 180f;
        DrawArc(origin, forward, minSpawnDistance, -180f, 180f, Color.yellow, false);
        DrawArc(origin, forward, maxSpawnDistance, -half, half, Color.green, true);
        DrawArc(origin, forward, despawnDistance, -half, half, Color.cyan, true);
        if (smartDirectionalSpawn)
        {
            DrawArc(origin, forward, rearMaxSpawnDistance, half, 360f - half, new Color(0.7f, 0.3f, 1f), true);
            DrawArc(origin, forward, rearDespawnDistance, half, 360f - half, new Color(1f, 0.45f, 0f), true);
            if (recycleHiddenAnimals) DrawArc(origin, forward, rearRecycleDistance, half, 360f - half, Color.gray, false);
        }
        // Alturas ilustrativas relativas ao player (com Ground Height ativo variam por grupo).
        DrawArc(origin + Vector3.up * minHeight, forward, maxSpawnDistance, -half, half, Color.magenta, true);
        DrawArc(origin + Vector3.up * maxHeight, forward, maxSpawnDistance, -half, half, Color.magenta, true);
        if (smartDirectionalSpawn)
        {
            DrawArc(origin + Vector3.up * minHeight, forward, rearMaxSpawnDistance, half, 360f - half, Color.magenta, true);
            DrawArc(origin + Vector3.up * maxHeight, forward, rearMaxSpawnDistance, half, 360f - half, Color.magenta, true);
        }
        Gizmos.color = Color.white; Gizmos.DrawLine(origin, origin + forward * Mathf.Min(maxSpawnDistance, 5f));
        if (fleeFromPlayer) { Gizmos.color = Color.red; Gizmos.DrawWireSphere(origin, fleeRadius); }
        if (hardDespawnDistance > 0f) { Gizmos.color = Color.gray; Gizmos.DrawWireSphere(origin, hardDespawnDistance); }
        if (showSpawnPoints && Application.isPlaying && spawnPoints != null)
        {
            Gizmos.color = Color.green;
            for (int i = 0; i < lastSpawnPointCount; i++)
                Gizmos.DrawWireSphere(spawnPoints[i].position, Mathf.Max(0.05f, spawnPoints[i].size * 0.5f));
        }
    }

    private static void DrawArc(Vector3 origin, Vector3 forward, float radius, float from, float to, Color color, bool sides)
    {
        if (radius <= 0f) return;
        Gizmos.color = color;
        int segments = Mathf.Max(4, Mathf.CeilToInt((to - from) / 6f));
        Vector3 first = origin + Quaternion.AngleAxis(from, Vector3.up) * forward * radius;
        Vector3 previous = first;
        for (int i = 1; i <= segments; i++)
        {
            float angle = Mathf.Lerp(from, to, (float)i / segments);
            Vector3 point = origin + Quaternion.AngleAxis(angle, Vector3.up) * forward * radius;
            Gizmos.DrawLine(previous, point); previous = point;
        }
        if (sides && to - from < 359f) { Gizmos.DrawLine(origin, first); Gizmos.DrawLine(origin, previous); }
    }
}
