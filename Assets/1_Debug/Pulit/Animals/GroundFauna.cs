
using UnityEngine;

[RequireComponent(typeof(ParticleSystem))]
public class GroundFauna : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private Transform player;
    [SerializeField] private LayerMask groundMask;

    [Header("Populacao")]
    [Min(1)]
    [SerializeField] private int maxAnimals = 30;

    [Min(1)]
    [SerializeField] private int groupSize = 5;

    [SerializeField] private float groupRadius = 1.5f;
    [SerializeField] private float spawnInterval = 1f;
    [SerializeField] private float minSpawnDistance = 5f;
    [SerializeField] private float maxSpawnDistance = 15f;
    [SerializeField] private float despawnDistance = 25f;

    [Header("Movimentacao")]
    [SerializeField] private float walkSpeed = 0.5f;
    [SerializeField] private float fleeSpeed = 2.5f;
    [SerializeField] private float fleeRadius = 3f;
    [SerializeField] private float wanderSpeed = 0.5f;

    [Header("Superficie")]
    [SerializeField] private float rayHeight = 2f;
    [SerializeField] private float rayDistance = 5f;
    [SerializeField] private float surfaceOffset = 0.025f;
    [SerializeField] private float maxSlope = 60f;
    [SerializeField] private float maxStepHeight = 0.3f;
    [SerializeField] private Vector3 rotationOffset;

    [Header("Visual")]
    [SerializeField]
    private Vector2 sizeRange =
        new Vector2(0.15f, 0.25f);

    [Header("Debug")]
    [SerializeField] private bool showGizmos = true;
    [SerializeField] private int activeAnimals;

    private ParticleSystem ps;
    private ParticleSystem.Particle[] particles;

    private float nextSpawn;

    private void Awake()
    {
        ps = GetComponent<ParticleSystem>();

        var main = ps.main;

        main.simulationSpace =
            ParticleSystemSimulationSpace.World;

        main.maxParticles = maxAnimals;
        main.startSpeed = 0f;
        main.gravityModifier = 0f;
        main.startRotation3D = true;
        main.loop = true;

        main.cullingMode =
            ParticleSystemCullingMode.AlwaysSimulate;

        var emission = ps.emission;
        emission.enabled = false;

        var shape = ps.shape;
        shape.enabled = false;

        particles =
            new ParticleSystem.Particle[maxAnimals];

        ps.Clear();
        ps.Play();
    }

    private void LateUpdate()
    {
        if (player == null)
            return;

        UpdateAnimals();

        if (Time.time >= nextSpawn)
        {
            nextSpawn = Time.time + spawnInterval;

            SpawnGroup();
        }

        activeAnimals = ps.particleCount;
    }

    private void SpawnGroup()
    {
        int available = maxAnimals - ps.particleCount;

        int amount = Mathf.Min(groupSize, available);

        if (amount <= 0)
            return;

        Vector2 direction = Random.insideUnitCircle.normalized;

        float distance = Random.Range(
            minSpawnDistance,
            maxSpawnDistance
        );

        Vector3 center = player.position +
            new Vector3(direction.x, 0f, direction.y)
            * distance;

        for (int i = 0; i < amount; i++)
        {
            Vector2 offset =
                Random.insideUnitCircle * groupRadius;

            Vector3 candidate = center +
                new Vector3(offset.x, 0f, offset.y);

            if (!FindGround(candidate, out RaycastHit hit))
                continue;

            Vector3 forward = Vector3.ProjectOnPlane(
                Vector3.forward,
                hit.normal
            ).normalized;

            ParticleSystem.EmitParams emit =
                new ParticleSystem.EmitParams();

            emit.position =
                hit.point + hit.normal * surfaceOffset;

            emit.velocity = Vector3.zero;

            emit.startSize = Random.Range(
                sizeRange.x,
                sizeRange.y
            );

            emit.startLifetime = Random.Range(25f, 40f);

            emit.rotation3D = GetRotation(
                forward,
                hit.normal
            );

            ps.Emit(emit, 1);
        }
    }

    private void UpdateAnimals()
    {
        int count = ps.GetParticles(particles);

        float dt = Time.deltaTime;

        for (int i = 0; i < count; i++)
        {
            ParticleSystem.Particle particle = particles[i];

            Vector3 position = particle.position;

            Vector3 away = position - player.position;
            away.y = 0f;

            float distance = away.magnitude;

            if ((position - player.position).sqrMagnitude >
                despawnDistance * despawnDistance)
            {
                particle.remainingLifetime = -1f;
                particles[i] = particle;
                continue;
            }

            float seed = (particle.randomSeed % 10000u)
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

            if (distance < fleeRadius && distance > 0.01f)
            {
                direction = (
                    away.normalized + direction * 0.3f
                ).normalized;

                speed = fleeSpeed;
            }

            Vector3 target =
                position + direction * speed * dt;

            if (FindGround(target, out RaycastHit hit))
            {
                Vector3 surfacePosition =
                    hit.point + hit.normal * surfaceOffset;

                float heightDifference = Mathf.Abs(
                    surfacePosition.y - position.y
                );

                if (heightDifference <= maxStepHeight)
                {
                    Vector3 forward = Vector3.ProjectOnPlane(
                        direction,
                        hit.normal
                    ).normalized;

                    particle.position = surfacePosition;

                    particle.rotation3D = GetRotation(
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

        return Vector3.Angle(
            hit.normal,
            Vector3.up
        ) <= maxSlope;
    }

    private Vector3 GetRotation(
        Vector3 direction,
        Vector3 normal)
    {
        if (direction.sqrMagnitude < 0.001f)
            direction = Vector3.ProjectOnPlane(
                Vector3.forward, normal
            );

        Quaternion rotation = Quaternion.LookRotation(
            -normal,
            direction
        );

        rotation *= Quaternion.Euler(rotationOffset);

        return rotation.eulerAngles;
    }

    private void OnDrawGizmosSelected()
    {
        if (!showGizmos || player == null)
            return;

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(
            player.position, fleeRadius
        );

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(
            player.position, minSpawnDistance
        );

        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(
            player.position, maxSpawnDistance
        );

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(
            player.position, despawnDistance
        );
    }
}
