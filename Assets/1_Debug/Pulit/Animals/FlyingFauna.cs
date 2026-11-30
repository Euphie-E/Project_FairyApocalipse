
using UnityEngine;

[DefaultExecutionOrder(1100)]
[RequireComponent(typeof(ParticleSystem))]
public class FlyingFauna : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private Transform player;
    [SerializeField] private Camera playerCamera;

    [Header("Populacao")]
    [Min(1)]
    [SerializeField] private int maxAnimals = 50;

    [Min(1)]
    [SerializeField] private int groupSize = 8;

    [SerializeField] private float groupRadius = 3f;
    [SerializeField] private float spawnInterval = 1f;

    [SerializeField] private float minSpawnDistance = 10f;
    [SerializeField] private float maxSpawnDistance = 30f;
    [SerializeField] private float despawnDistance = 50f;

    [Header("Smart Spawn e Despawn")]
    [SerializeField] private bool spawnOutsideView = true;
    [SerializeField] private bool despawnOutsideView = true;

    [SerializeField] private float visibilityPadding = 1f;

    [Min(1)]
    [SerializeField] private int spawnAttempts = 8;

    [Header("Altura relativa ao Player no Spawn")]
    [SerializeField] private float minHeight = 2f;
    [SerializeField] private float maxHeight = 6f;
    [SerializeField] private float heightVariation = 1f;

    [Header("Movimentacao")]
    [SerializeField] private float flySpeed = 1f;
    [SerializeField] private float acceleration = 3f;

    [SerializeField] private float wanderSpeed = 0.5f;
    [SerializeField] private float wanderStrength = 0.5f;

    [SerializeField] private float verticalSpeed = 1f;
    [SerializeField] private float verticalStrength = 1f;

    [Header("Bandos")]
    [SerializeField] private float cohesion = 0.8f;
    [SerializeField] private float preferredGroupRadius = 3f;

    [Header("Fuga do Jogador")]
    [SerializeField] private bool fleeFromPlayer = false;
    [SerializeField] private float fleeRadius = 4f;
    [SerializeField] private float fleeSpeed = 4f;

    [Header("Visual")]
    [SerializeField]
    private Vector2 sizeRange =
        new Vector2(0.08f, 0.15f);

    [ColorUsage(true, true)]
    [SerializeField] private Color baseColor = Color.white;

    [Header("Pulsacao")]
    [SerializeField] private bool pulseEnabled = false;
    [SerializeField] private float pulseSpeed = 1.5f;

    [Range(0f, 1f)]
    [SerializeField] private float minBrightness = 0.1f;

    [Header("Debug")]
    [SerializeField] private bool showGizmos = true;
    [SerializeField] private int activeAnimals;
    [SerializeField] private int activeGroups;
    [SerializeField] private int visibleAnimals;
    [SerializeField] private int hiddenAnimals;

    private ParticleSystem ps;

    private ParticleSystem.Particle[] particles;

    private readonly Plane[] cameraPlanes =
        new Plane[6];

    private struct FlightGroup
    {
        public Vector3 center;
        public int count;
        public float heading;
        public float altitude;
    }

    private FlightGroup[] groups;

    private int capacity;
    private bool cameraReady;
    private float nextSpawn;

    private const float ParticleLifetime = 3600f;

    private void Awake()
    {
        ps = GetComponent<ParticleSystem>();

        if (playerCamera == null)
            playerCamera = Camera.main;

        capacity = Mathf.Clamp(maxAnimals, 1, 1000);

        particles =
            new ParticleSystem.Particle[capacity];

        groups = new FlightGroup[capacity];

        ConfigureParticleSystem();

        ps.Stop(
            false,
            ParticleSystemStopBehavior.StopEmittingAndClear
        );

        ps.Play(false);
    }

    private void ConfigureParticleSystem()
    {
        var main = ps.main;

        main.simulationSpace =
            ParticleSystemSimulationSpace.World;

        main.maxParticles = capacity;
        main.startLifetime = ParticleLifetime;
        main.startSpeed = 0f;
        main.startRotation3D = false;
        main.gravityModifier = 0f;
        main.simulationSpeed = 1f;
        main.loop = true;
        main.prewarm = false;

        main.cullingMode =
            ParticleSystemCullingMode.AlwaysSimulate;

        var emission = ps.emission;
        emission.enabled = false;

        var shape = ps.shape;
        shape.enabled = false;

        var noise = ps.noise;
        noise.enabled = false;

        var velocity = ps.velocityOverLifetime;
        velocity.enabled = false;

        var force = ps.forceOverLifetime;
        force.enabled = false;

        var collision = ps.collision;
        collision.enabled = false;

        var rotation = ps.rotationOverLifetime;
        rotation.enabled = false;
    }

    private void LateUpdate()
    {
        if (player == null)
            return;

        UpdateCameraPlanes();

        int count = ps.GetParticles(particles);

        CalculateGroups(count);
        UpdateAnimals(count);

        if (Time.time >= nextSpawn)
        {
            nextSpawn = Time.time +
                Mathf.Max(0.05f, spawnInterval);

            SpawnGroup();
        }

        activeAnimals = ps.particleCount;
    }

    private void UpdateCameraPlanes()
    {
        if (playerCamera == null)
            playerCamera = Camera.main;

        cameraReady =
            playerCamera != null &&
            playerCamera.isActiveAndEnabled;

        if (!cameraReady)
            return;

        GeometryUtility.CalculateFrustumPlanes(
            playerCamera,
            cameraPlanes
        );
    }

    private bool IsInsideCamera(
        Vector3 position,
        float size)
    {
        if (!cameraReady)
            return true;

        float extent =
            Mathf.Max(0.01f, size) * 0.75f +
            visibilityPadding;

        Bounds bounds = new Bounds(
            position,
            Vector3.one * extent * 2f
        );

        return GeometryUtility.TestPlanesAABB(
            cameraPlanes,
            bounds
        );
    }

    private int GetGroupIndex(uint seed)
    {
        return (int)(seed % (uint)capacity);
    }

    private uint CreateSeed(int groupIndex)
    {
        return
            (uint)Random.Range(1, 1000000)
            * (uint)capacity
            + (uint)groupIndex;
    }

    private void CalculateGroups(int count)
    {
        activeGroups = 0;

        for (int i = 0; i < groups.Length; i++)
        {
            groups[i].center = Vector3.zero;
            groups[i].count = 0;
        }

        for (int i = 0; i < count; i++)
        {
            int index = GetGroupIndex(
                particles[i].randomSeed
            );

            groups[index].center +=
                particles[i].position;

            groups[index].count++;
        }

        for (int i = 0; i < groups.Length; i++)
        {
            if (groups[i].count <= 0)
                continue;

            groups[i].center /= groups[i].count;

            activeGroups++;
        }
    }

    private int FindAvailableGroup()
    {
        for (int i = 0; i < groups.Length; i++)
        {
            if (groups[i].count == 0)
                return i;
        }

        return -1;
    }

    private void SpawnGroup()
    {
        int available =
            capacity - ps.particleCount;

        int amount =
            Mathf.Min(groupSize, available);

        if (amount <= 0)
            return;

        if (spawnOutsideView && !cameraReady)
            return;

        int groupIndex = FindAvailableGroup();

        if (groupIndex < 0)
            return;

        for (int attempt = 0;
             attempt < spawnAttempts;
             attempt++)
        {
            Vector2 radial =
                Random.insideUnitCircle.normalized;

            float distance = Random.Range(
                minSpawnDistance,
                maxSpawnDistance
            );

            float altitude = player.position.y +
                Random.Range(minHeight, maxHeight);

            Vector3 center = player.position +
                new Vector3(radial.x, 0f, radial.y)
                * distance;

            center.y = altitude;

            float heading = Random.Range(
                0f,
                Mathf.PI * 2f
            );

            Vector3 direction = new Vector3(
                Mathf.Cos(heading),
                0f,
                Mathf.Sin(heading)
            );

            int spawned = 0;

            for (int i = 0; i < amount; i++)
            {
                Vector2 offset =
                    Random.insideUnitCircle *
                    groupRadius;

                Vector3 position = center +
                    new Vector3(
                        offset.x,
                        Random.Range(
                            -heightVariation,
                            heightVariation
                        ),
                        offset.y
                    );

                Vector3 difference =
                    position - player.position;

                difference.y = 0f;

                float sqrDistance =
                    difference.sqrMagnitude;

                if (sqrDistance <
                    minSpawnDistance * minSpawnDistance)
                    continue;

                if (sqrDistance >
                    maxSpawnDistance * maxSpawnDistance)
                    continue;

                float size = Random.Range(
                    sizeRange.x,
                    sizeRange.y
                );

                if (spawnOutsideView &&
                    IsInsideCamera(position, size))
                    continue;

                var emit = new ParticleSystem.EmitParams();

                emit.position = position;

                emit.velocity =
                    direction * flySpeed *
                    Random.Range(0.8f, 1.2f);

                emit.startSize = size;
                emit.startLifetime = ParticleLifetime;
                emit.rotation = 0f;
                emit.startColor = baseColor;

                emit.randomSeed =
                    CreateSeed(groupIndex);

                ps.Emit(emit, 1);

                spawned++;
            }

            if (spawned > 0)
            {
                groups[groupIndex].heading = heading;
                groups[groupIndex].altitude = altitude;
                groups[groupIndex].center = center;
                groups[groupIndex].count = spawned;

                activeGroups++;

                return;
            }
        }
    }

    private void UpdateAnimals(int count)
    {
        float dt = Time.deltaTime;
        float time = Time.time;

        visibleAnimals = 0;
        hiddenAnimals = 0;

        float despawnSqr =
            despawnDistance * despawnDistance;

        float fleeSqr = fleeRadius * fleeRadius;

        for (int i = 0; i < count; i++)
        {
            ParticleSystem.Particle particle =
                particles[i];

            Vector3 position = particle.position;

            Vector3 difference =
                position - player.position;

            bool visible = IsInsideCamera(
                position,
                particle.startSize
            );

            bool tooFar =
                difference.sqrMagnitude > despawnSqr;

            // Despawn inteligente.
            if (tooFar &&
                (!despawnOutsideView || !visible))
            {
                particle.remainingLifetime = -1f;
                particles[i] = particle;
                continue;
            }

            if (visible)
                visibleAnimals++;
            else
                hiddenAnimals++;

            // Evita expiracao automatica.
            if (particle.remainingLifetime < 2f)
            {
                particle.remainingLifetime =
                    ParticleLifetime;
            }

            int groupIndex =
                GetGroupIndex(particle.randomSeed);

            FlightGroup group = groups[groupIndex];

            float seed =
                (particle.randomSeed % 10000u)
                * 0.01f;

            // Direcao compartilhada pelo bando.
            float groupAngle = group.heading +
                Mathf.Sin(
                    time * wanderSpeed +
                    groupIndex * 1.37f
                ) * wanderStrength;

            // Pequena variacao individual.
            float individualAngle =
                Mathf.Sin(
                    time * wanderSpeed * 1.7f + seed
                ) * wanderStrength * 0.35f;

            float angle =
                groupAngle + individualAngle;

            Vector3 direction = new Vector3(
                Mathf.Cos(angle),
                0f,
                Mathf.Sin(angle)
            );

            // Coesao do bando.
            Vector3 toCenter =
                group.center - position;

            toCenter.y = 0f;

            Vector3 cohesionDirection =
                Vector3.ClampMagnitude(
                    toCenter /
                    Mathf.Max(0.1f, preferredGroupRadius),
                    1f
                );

            direction +=
                cohesionDirection * cohesion;

            direction = direction.normalized;

            float speed =
                flySpeed * Mathf.Lerp(
                    0.85f,
                    1.15f,
                    Mathf.Repeat(seed, 1f)
                );

            // Fuga opcional.
            if (fleeFromPlayer &&
                difference.sqrMagnitude < fleeSqr)
            {
                Vector3 away = difference;
                away.y = 0f;

                if (away.sqrMagnitude > 0.001f)
                {
                    direction = (
                        away.normalized +
                        direction * 0.25f
                    ).normalized;
                }

                speed = fleeSpeed;
            }

            // Movimento vertical.
            float targetHeight = group.altitude +
                Mathf.Sin(
                    time * verticalSpeed + seed
                ) * heightVariation;

            float vertical = Mathf.Clamp(
                (targetHeight - position.y)
                * verticalStrength,
                -flySpeed,
                flySpeed
            );

            Vector3 desiredVelocity =
                direction * speed +
                Vector3.up * vertical;

            particle.velocity = Vector3.MoveTowards(
                particle.velocity,
                desiredVelocity,
                acceleration * dt
            );

            // Pulsacao individual dos vagalumes.
            if (pulseEnabled)
            {
                float pulse =
                    Mathf.Sin(
                        time * pulseSpeed *
                        Mathf.PI * 2f + seed
                    ) * 0.5f + 0.5f;

                pulse = Mathf.Pow(pulse, 2f);

                float brightness = Mathf.Lerp(
                    minBrightness,
                    1f,
                    pulse
                );

                Color color = baseColor;
                color.a *= brightness;

                particle.startColor = color;
            }
            else
            {
                particle.startColor = baseColor;
            }

            particles[i] = particle;
        }

        ps.SetParticles(particles, count);
    }

    private void OnValidate()
    {
        maxAnimals = Mathf.Clamp(
            maxAnimals, 1, 1000
        );

        groupSize = Mathf.Clamp(
            groupSize, 1, maxAnimals
        );

        groupRadius = Mathf.Max(0f, groupRadius);

        spawnInterval = Mathf.Max(
            0.05f, spawnInterval
        );

        minSpawnDistance = Mathf.Max(
            0f, minSpawnDistance
        );

        maxSpawnDistance = Mathf.Max(
            minSpawnDistance, maxSpawnDistance
        );

        maxHeight = Mathf.Max(
            minHeight, maxHeight
        );

        heightVariation = Mathf.Max(
            0f, heightVariation
        );

        despawnDistance = Mathf.Max(
            maxSpawnDistance + 1f,
            despawnDistance
        );

        flySpeed = Mathf.Max(0f, flySpeed);
        fleeSpeed = Mathf.Max(0f, fleeSpeed);

        acceleration = Mathf.Max(
            0.01f, acceleration
        );

        visibilityPadding = Mathf.Max(
            0f, visibilityPadding
        );

        sizeRange.x = Mathf.Max(
            0.001f, sizeRange.x
        );

        sizeRange.y = Mathf.Max(
            sizeRange.x, sizeRange.y
        );
    }

    private void OnDrawGizmosSelected()
    {
        if (!showGizmos || player == null)
            return;

        Gizmos.color = Color.yellow;

        Gizmos.DrawWireSphere(
            player.position,
            minSpawnDistance
        );

        Gizmos.color = Color.green;

        Gizmos.DrawWireSphere(
            player.position,
            maxSpawnDistance
        );

        Gizmos.color = Color.cyan;

        Gizmos.DrawWireSphere(
            player.position,
            despawnDistance
        );

        if (fleeFromPlayer)
        {
            Gizmos.color = Color.red;

            Gizmos.DrawWireSphere(
                player.position,
                fleeRadius
            );
        }

        Vector3 min = player.position +
            Vector3.up * minHeight;

        Vector3 max = player.position +
            Vector3.up * maxHeight;

        Gizmos.color = Color.magenta;

        Gizmos.DrawWireCube(
            (min + max) * 0.5f,
            new Vector3(
                maxSpawnDistance * 2f,
                maxHeight - minHeight,
                maxSpawnDistance * 2f
            )
        );
    }
}