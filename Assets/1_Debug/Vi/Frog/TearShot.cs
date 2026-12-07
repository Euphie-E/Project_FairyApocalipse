using UnityEngine;

public class TearShot : MonoBehaviour
{
    [Header("Tear Audio")]
    [SerializeField] private AudioSource fallingAudio;
    [SerializeField] private AudioSource splashAudio;

    [Header("Ground Detection")]
    [SerializeField] private LayerMask groundLayers;

    [Min(0.01f)]
    [SerializeField] private float impactDistance = 0.15f;

    [Header("Visual da Gota (Opcional)")]
    [SerializeField] private Renderer tearRenderer;

    private bool hasPlayedSplash;
    private bool hasPreviousPosition;

    private Vector3 previousBottom;

    private Transform tearRoot;

    private readonly RaycastHit[] groundHits =
        new RaycastHit[32];

    private void Awake()
    {
        Rigidbody rb = GetComponentInParent<Rigidbody>();

        tearRoot = rb != null
            ? rb.transform
            : transform;

        if (tearRenderer == null)
        {
            tearRenderer =
                tearRoot.GetComponentInChildren<MeshRenderer>();

            if (tearRenderer == null)
            {
                tearRenderer = tearRoot
                    .GetComponentInChildren<SkinnedMeshRenderer>();
            }
        }
    }

    private void OnEnable()
    {
        hasPlayedSplash = false;
        hasPreviousPosition = false;
    }

    private void LateUpdate()
    {
        if (hasPlayedSplash)
            return;

        CheckGroundImpact();
    }

    // EMPURRAO ORIGINAL DO JOGADOR

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            other.GetComponent<PlayerDeathController>()
                .Push(transform.position);
        }
    }

    // POSICAO INFERIOR DA GOTA

    private Vector3 GetBottomPosition()
    {
        if (tearRenderer != null)
        {
            Bounds bounds = tearRenderer.bounds;

            return new Vector3(
                bounds.center.x,
                bounds.min.y,
                bounds.center.z
            );
        }

        return transform.position;
    }

    // DETECTAR PROXIMIDADE COM O CHAO

    private void CheckGroundImpact()
    {
        Vector3 bottom = GetBottomPosition();

        float previousY = hasPreviousPosition
            ? previousBottom.y
            : bottom.y;

        float originY = Mathf.Max(
            previousY,
            bottom.y
        ) + 0.25f;

        Vector3 origin = new Vector3(
            bottom.x,
            originY,
            bottom.z
        );

        float rayDistance =
            originY - bottom.y + impactDistance;

        int hitCount = Physics.RaycastNonAlloc(
            origin,
            Vector3.down,
            groundHits,
            rayDistance,
            groundLayers,
            QueryTriggerInteraction.Ignore
        );

        Debug.DrawRay(
            origin,
            Vector3.down * rayDistance,
            Color.cyan
        );

        float closestDistance = float.MaxValue;
        bool foundGround = false;

        Vector3 impactPosition = Vector3.zero;

        for (int i = 0; i < hitCount; i++)
        {
            RaycastHit hit = groundHits[i];

            if (hit.collider == null)
                continue;

            // Ignorar os colliders da propria gota
            if (hit.collider.transform.IsChildOf(tearRoot))
                continue;

            if (hit.distance < closestDistance)
            {
                closestDistance = hit.distance;
                impactPosition = hit.point;
                foundGround = true;
            }
        }

        previousBottom = bottom;
        hasPreviousPosition = true;

        if (foundGround)
        {
            PlaySplash(impactPosition);
        }
    }

    // REPRODUZIR SPLASH

    public void PlaySplash(Vector3 position)
    {
        if (hasPlayedSplash)
            return;

        if (splashAudio == null ||
            splashAudio.clip == null)
        {
            Debug.LogWarning(
                "[TearShot] Splash Audio nao configurado."
            );

            return;
        }

        hasPlayedSplash = true;

        if (fallingAudio != null)
            fallingAudio.Stop();

        AudioSource impactSource = Instantiate(
            splashAudio,
            position,
            Quaternion.identity
        );

        impactSource.gameObject.name =
            "TearSplash_Temporary";

        impactSource.playOnAwake = false;
        impactSource.loop = false;
        impactSource.mute = false;
        impactSource.enabled = true;
        impactSource.spatialBlend = 1f;

        impactSource.gameObject.SetActive(true);
        impactSource.Play();

        float duration = impactSource.clip.length /
            Mathf.Max(
                Mathf.Abs(impactSource.pitch),
                0.01f
            );

        Destroy(
            impactSource.gameObject,
            duration + 0.2f
        );

        Debug.Log(
            "[TearShot] Splash no chao: " + position
        );
    }
}