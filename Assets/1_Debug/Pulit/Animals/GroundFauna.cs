
using UnityEngine;

[DefaultExecutionOrder(1100)]
[RequireComponent(typeof(ParticleSystem))]
public class GroundFauna : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private Transform player;
    [SerializeField] private Camera playerCamera;
    [SerializeField] private LayerMask groundMask;

    [Header("Populacao")]
    [Min(1)]
    [SerializeField] private int maxAnimals = 60;

    [Min(1)]
    [SerializeField] private int groupSize = 8;

    [SerializeField] private float groupRadius = 2.5f;
    [SerializeField] private float spawnInterval = 0.5f;
    [SerializeField] private float minSpawnDistance = 12f;
    [SerializeField] private float maxSpawnDistance = 25f;
    [SerializeField] private float despawnDistance = 40f;

    [Header("Smart Spawn e Despawn")]
    [SerializeField] private bool spawnOutsideView = true;
    [SerializeField] private bool despawnOutsideView = true;

    [Min(0)]
    [SerializeField] private float visibilityPadding = 0.5f;

    [Min(1)]
    [SerializeField] private int spawnAttempts = 8;

    [Header("Movimentacao")]
    [SerializeField] private float walkSpeed = 0.35f;
    [SerializeField] private float fleeSpeed = 2.2f;
    [SerializeField] private float fleeRadius = 4f;
    [SerializeField] private float wanderSpeed = 0.3f;

    [Header("Superficie")]
    [SerializeField] private float rayHeight = 3f;
    [SerializeField] private float rayDistance = 8f;
    [SerializeField] private float surfaceOffset = 0.015f;
    [SerializeField] private float maxSlope = 55f;
    [SerializeField] private float maxStepHeight = 0.25f;

    [Header("Rotacao")]
    [SerializeField] private bool alignToSurface = true;
    [SerializeField] private Vector3 rotationOffset;

    [Header("Visual")]
    [SerializeField]
    private Vector2 sizeRange =
        new Vector2(0.08f, 0.16f);

    [Header("Debug")]
    [SerializeField] private bool showGizmos = true;
    [SerializeField] private int activeAnimals;
    [SerializeField] private int visibleAnimals;
    [SerializeField] private int hiddenAnimals;

    private ParticleSystem ps;
    private ParticleSystem.Particle[] particles;

    private readonly Plane[] cameraPlanes = new Plane[6];

    private bool cameraReady;
    private float nextSpawn;

    private const float ParticleLifetime = 3600f;

    private void Awake()
    {
        ps = GetComponent<ParticleSystem>();

        if (playerCamera == null)
            playerCamera = Camera.main;

        ConfigureParticleSystem();

        particles =
            new ParticleSystem.Particle[maxAnimals];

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

        main.maxParticles = maxAnimals;
        main.startSpeed = 0f;
        main.gravityModifier = 0f;
        main.startRotation3D = true;
        main.startLifetime = ParticleLifetime;
        main.loop = true;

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

        UpdateAnimals();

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
        // Sem uma camera valida, considera visivel.
        // Evita spawn e despawn inesperados.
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

    private void SpawnGroup()
    {
        int available =
            maxAnimals - ps.particleCount;

        int amount =
            Mathf.Min(groupSize, available);

        if (amount <= 0)
            return;

        if (spawnOutsideView && !cameraReady)
            return;

        int spawned = 0;

        for (int attempt = 0;
             attempt < spawnAttempts && spawned < amount;
             attempt++)
        {
            Vector2 randomDirection =
                Random.insideUnitCircle.normalized;

            float distance = Random.Range(
                minSpawnDistance,
                maxSpawnDistance
            );

            Vector3 center = player.position +
                new Vector3(
                    randomDirection.x,
                    0f,
                    randomDirection.y
                ) * distance;

            // Uma direcao inicial compartilhada pelo grupo.
            float angle = Random.Range(
                0f,
                Mathf.PI * 2f
            );

            Vector3 groupDirection = new Vector3(
                Mathf.Cos(angle),
                0f,
                Mathf.Sin(angle)
            );

            int remaining = amount - spawned;

            for (int i = 0; i < remaining; i++)
            {
                Vector2 offset =
                    Random.insideUnitCircle *
                    groupRadius;

                Vector3 candidate = center +
                    new Vector3(
                        offset.x,
                        0f,
                        offset.y
                    );

                if (!IsValidSpawnDistance(candidate))
                    continue;

                if (!FindGround(
                    candidate,
                    out RaycastHit hit))
                    continue;

                Vector3 spawnPosition =
                    hit.point +
                    hit.normal * surfaceOffset;

                if (!IsValidSpawnDistance(spawnPosition))
                    continue;

                float animalSize = Random.Range(
                    sizeRange.x,
                    sizeRange.y
                );

                if (spawnOutsideView &&
                    IsInsideCamera(
                        spawnPosition,
                        animalSize))
                {
                    continue;
                }

                Vector3 forward =
                    Vector3.ProjectOnPlane(
                        groupDirection,
                        hit.normal
                    ).normalized;

                ParticleSystem.EmitParams emit =
                    new ParticleSystem.EmitParams();

                emit.position = spawnPosition;
                emit.velocity = Vector3.zero;
                emit.startSize = animalSize;
                emit.startLifetime = ParticleLifetime;

                emit.rotation3D = GetRotation(
                    forward,
                    hit.normal
                );

                emit.randomSeed = (uint)Random.Range(
                    1,
                    int.MaxValue
                );

                ps.Emit(emit, 1);

                spawned++;

                if (spawned >= amount)
                    break;
            }

            // Preserva o agrupamento caso tenha
            // encontrado uma regiao valida.
            if (spawned > 0)
                break;
        }
    }

    private bool IsValidSpawnDistance(Vector3 position)
    {
        Vector3 difference =
            position - player.position;

        difference.y = 0f;

        float sqrDistance =
            difference.sqrMagnitude;

        return sqrDistance >=
                   minSpawnDistance * minSpawnDistance
            && sqrDistance <=
                   maxSpawnDistance * maxSpawnDistance;
    }

    private void UpdateAnimals()
    {
        int count = ps.GetParticles(particles);

        float dt = Time.deltaTime;

        visibleAnimals = 0;
        hiddenAnimals = 0;

        float despawnSqr =
            despawnDistance * despawnDistance;

        float fleeSqr =
            fleeRadius * fleeRadius;

        for (int i = 0; i < count; i++)
        {
            ParticleSystem.Particle particle =
                particles[i];

            Vector3 position = particle.position;

            Vector3 playerDifference =
                position - player.position;

            bool visible = IsInsideCamera(
                position,
                particle.startSize
            );

            bool tooFar =
                playerDifference.sqrMagnitude >
                despawnSqr;

            // Remove apenas quando distante e,
            // opcionalmente, fora da camera.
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

            // Impede que a particula expire
            // automaticamente durante o gameplay.
            if (particle.remainingLifetime < 2f)
            {
                particle.remainingLifetime =
                    ParticleLifetime;
            }

            Vector3 away = playerDifference;
            away.y = 0f;

            float seed =
                (particle.randomSeed % 10000u)
                * 0.01f;

            float angle = Mathf.PerlinNoise(
                seed,
                Time.time * wanderSpeed
            ) * Mathf.PI * 4f;

            Vector3 direction = new Vector3(
                Mathf.Cos(angle),
                0f,
                Mathf.Sin(angle)
            );

            float speed = walkSpeed;

            // Fuga do jogador.
            if (playerDifference.sqrMagnitude < fleeSqr)
            {
                if (away.sqrMagnitude > 0.0001f)
                {
                    direction = (
                        away.normalized +
                        direction * 0.3f
                    ).normalized;
                }

                speed = fleeSpeed;
            }

            Vector3 target =
                position + direction * speed * dt;

            if (FindGround(
                target,
                out RaycastHit hit))
            {
                Vector3 surfacePosition =
                    hit.point +
                    hit.normal * surfaceOffset;

                float heightDifference =
                    Mathf.Abs(
                        surfacePosition.y -
                        position.y
                    );

                if (heightDifference <= maxStepHeight)
                {
                    Vector3 forward =
                        Vector3.ProjectOnPlane(
                            direction,
                            hit.normal
                        ).normalized;

                    particle.position =
                        surfacePosition;

                    particle.rotation3D =
                        GetRotation(
                            forward,
                            hit.normal
                        );
                }
            }

            particle.velocity = Vector3.zero;

            particles[i] = particle;
        }

        ps.SetParticles(particles, count);
    }

    private bool FindGround(
        Vector3 position,
        out RaycastHit hit)
    {
        Vector3 origin =
            position + Vector3.up * rayHeight;

        bool found = Physics.Raycast(
            origin,
            Vector3.down,
            out hit,
            rayDistance,
            groundMask,
            QueryTriggerInteraction.Ignore
        );

        if (!found)
            return false;

        float slope = Vector3.Angle(
            hit.normal,
            Vector3.up
        );

        return slope <= maxSlope;
    }

    private Vector3 GetRotation(
        Vector3 direction,
        Vector3 normal)
    {
        Vector3 up = alignToSurface
            ? normal
            : Vector3.up;

        direction = Vector3.ProjectOnPlane(
            direction,
            up
        );

        if (direction.sqrMagnitude < 0.001f)
        {
            direction = Vector3.ProjectOnPlane(
                Vector3.forward,
                up
            );
        }

        Quaternion rotation = Quaternion.LookRotation(
            -up,
            direction.normalized
        );

        rotation *= Quaternion.Euler(rotationOffset);

        return rotation.eulerAngles;
    }

    private void OnValidate()
    {
        maxAnimals = Mathf.Max(1, maxAnimals);
        groupSize = Mathf.Clamp(
            groupSize, 1, maxAnimals
        );

        minSpawnDistance =
            Mathf.Max(0f, minSpawnDistance);

        maxSpawnDistance = Mathf.Max(
            minSpawnDistance,
            maxSpawnDistance
        );

        despawnDistance = Mathf.Max(
            maxSpawnDistance + 1f,
            despawnDistance
        );

        groupRadius = Mathf.Max(0f, groupRadius);
        rayHeight = Mathf.Max(0.01f, rayHeight);
        rayDistance = Mathf.Max(0.01f, rayDistance);
        maxStepHeight = Mathf.Max(0f, maxStepHeight);
        maxSlope = Mathf.Clamp(maxSlope, 0f, 89f);

        sizeRange.x = Mathf.Max(0.01f, sizeRange.x);

        sizeRange.y = Mathf.Max(
            sizeRange.x,
            sizeRange.y
        );
    }

    private void OnDrawGizmosSelected()
    {
        if (!showGizmos || player == null)
            return;

        Gizmos.color = Color.red;

        Gizmos.DrawWireSphere(
            player.position,
            fleeRadius
        );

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
    }
}
