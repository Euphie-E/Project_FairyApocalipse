using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class TimeTravel : MonoBehaviour
{
    /* [Header("Input")]
    [SerializeField] private InputActionAsset inputActions;

    private InputActionMap playerMap;
    private InputAction resetAction;
    private InputAction travelAction; */



    [Header("Layers")]
    private int playerLayer;
    public int pastLayer;
    public int futureLayer;
    int notPlayer;
    int realPlayer;
    [SerializeField] SphereCollider layerCheckBody;
    [SerializeField] SphereCollider layerCheckFeet;

    [Header("Player")]
    [SerializeField] public bool isTravelling = false;
    [SerializeField] private float travelDuration = 3f;
    private float travelDurationTimer;

    [SerializeField] private float cooldown = 5f;
    private float cooldownTimer;
    private bool onCooldown = false;

    [Header("Cameras")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private Camera pastCamera;

    [Header("Minimapa")]
    [SerializeField] private MinimapController minimapController;

    [Header("Time Shader")]
    [SerializeField] private Material timeTravelMaterial;
    [SerializeField] private Transform timeDomeTransform;

    [Header("Time Dome")]
    [SerializeField] private MeshRenderer timeDome;
    [Header("Sphere Size")]
    [SerializeField] private float sphereRadius = 2.5f;
    [SerializeField] private float minSphereRadius = 1f;
    [SerializeField] private float maxSphereRadius = 5f;
    [SerializeField] private float scrollSensitivity = 1f;
    [Header("Fada")]
    [SerializeField] public bool hasFairy = true;
    public bool TravelBlocked;//{ get; private set; }
    PlayerSwingController psc;

    [Header("Time Travel Audio")]
    [SerializeField] private AudioSource travelAudioSource;
    [SerializeField] private float travelSoundDuration = 3f;

    [Header("Boss Audio")]
    [SerializeField] private BossAudioController bossPastAudio;
    [SerializeField] private BossAudioController bossFutureAudio;

    [Header("Ambientes - Cena Index 1")]
    [SerializeField]
    private string[] ambientePastCena1 =
{
    "Ambiente",
    "Ambiente1"
};

    [SerializeField]
    private string[] ambienteFutureCena1 =
    {
    "AmbienteFuturo"
};

    [Header("Ambientes - Cena Index 2")]
    [SerializeField]
    private string[] ambientePastCena2 =
        new string[0];

    [SerializeField]
    private string[] ambienteFutureCena2 =
        new string[0];
    public void SetTravelBlocked(bool blocked)
    {
        TravelBlocked = blocked;

        // Entrou na area bloqueada estando no passado
        if (blocked && isTravelling)
        {
            EndTravel(true);
        }
    }

    private void Awake()
    {
        /* playerMap = inputActions.FindActionMap("Player");
        resetAction = inputActions.FindAction("Reset");
        travelAction = inputActions.FindAction("Travel"); */

        playerLayer = LayerMask.NameToLayer("Player");
        futureLayer = LayerMask.NameToLayer("Future");
        pastLayer = LayerMask.NameToLayer("Past");

        travelDurationTimer = travelDuration;
        cooldownTimer = cooldown;
    }

    private void Start()
    {
        // Inputs
        // PlayerInput.Instance.AddAction(HandleReset,4);
        PlayerInput.Instance.AddAction(StartTravel, 5);


        // Estado físico inicial: FUTURO
        Physics.IgnoreLayerCollision(playerLayer, futureLayer, false);
        Physics.IgnoreLayerCollision(playerLayer, pastLayer, true);
        notPlayer = 1 << pastLayer;
        realPlayer = 1 << futureLayer;

        // Main Camera nunca renderiza o passado.
        SetMainCameraToFuture();

        // Past Camera só será usada durante a habilidade.
        pastCamera.enabled = false;

        // Dome começa desligado.
        //timeDome.enabled = false;

        psc = GetComponent<PlayerSwingController>();

        // O jogador inicia no futuro.
        SincronizarMinimapa(false);
        SincronizarBossAudio(false);
        SincronizarAmbientes(false);
    }

    /* private void OnEnable()
    {
        playerMap.Enable();
    }
    */
    private void OnDisable()
    {
        StopTravelSound();
        PararTodosAmbientes();
        // playerMap.Disable();
    } 

    private void Update()
    {
        HandleTravel();
        HandleSphereSize();
        UpdateTimeShader();
    }

    public void HandleReset(InputAction.CallbackContext ctx)
    {
        //if (resetAction.WasPressedThisFrame())
        //{
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        //}
    }

    private void HandleTravel()
    {
        // Cooldown
        if (onCooldown)
        {
            cooldownTimer -= Time.deltaTime;

            if (cooldownTimer <= 0f)
            {
                onCooldown = false;
                cooldownTimer = cooldown;
            }
        }

        // Duração da viagem
        if (isTravelling)
        {
            travelDurationTimer -= Time.deltaTime;

            if (travelDurationTimer <= 0f)
            {
                EndTravel();
            }
        }

        // Ativação manual
        //if (travelAction.WasPressedThisFrame() && !isTravelling && !onCooldown)
        //{
        //    StartTravel();
        //}
    }

    IEnumerator Blinking()
    {
        TravelBlocked = true;
        yield return new WaitForSeconds(0.3f);
        TravelBlocked = false;
        yield return new WaitForSeconds(0.3f);
        TravelBlocked = true;
        yield return new WaitForSeconds(0.3f);
        TravelBlocked = false;
        yield return new WaitForSeconds(0.3f);
        blink = null;
    }
    Coroutine blink = null;
    private void StartTravel(InputAction.CallbackContext ctx)
    {
        if (!ctx.performed) return;

        // Não permite viajar sem ter coletado a fada
        if (!hasFairy && !isTravelling)
        {
            Debug.Log("Você precisa coletar a fada para viajar no tempo.");
            return;
        }

        if (onCooldown) return;
        if (!CheckTravel())
        {
            blink ??= StartCoroutine(Blinking());
            return;
        }
        if (TravelBlocked)
            return;
        if (isTravelling)
        {
            EndTravel();
            return;
        }
        isTravelling = true;
        travelDurationTimer = travelDuration;

        SincronizarAmbientes(true);

        PlayTravelSound();
        Debug.Log("Viajei pro passado");

        // Física do passado
        Physics.IgnoreLayerCollision(playerLayer, futureLayer, true);
        Physics.IgnoreLayerCollision(playerLayer, pastLayer, false);
        PlayerStateController.Instance.ActivatePastLayer();
        notPlayer = 1 << futureLayer;
        realPlayer = 1 << pastLayer;

        // Visual do passado
        pastCamera.enabled = true;
        SincronizarMinimapa(true);
        SincronizarBossAudio(true);
        //timeDome.enabled = true;
        if (DataManager.Instance != null)
            DataManager.Instance.AddData(DataManager.Data.TimeTravel, 1);
    }
  
    private void PlayTravelSound()
    {
        if (travelAudioSource == null) return;

        travelAudioSource.Stop();
        travelAudioSource.loop = false;
        travelAudioSource.time = 0f;

        travelAudioSource.Play();

        travelAudioSource.SetScheduledEndTime(
            AudioSettings.dspTime + travelSoundDuration
        );
    }

    private void StopTravelSound()
    {
        if (travelAudioSource == null) return;

        travelAudioSource.Stop();
    }

    public void CollectFairy()
    {
        if (hasFairy) return;

        hasFairy = true;

        Debug.Log("Fada coletada! Viagem temporal liberada.");
    }

    private void EndTravel(bool force = false)
    {
        if (!force && !CheckTravel()) return;
        isTravelling = false;
        GCamarada.AudioManager.I?.UpdateMusicTimeline(false);
        SincronizarAmbientes(false);
        Debug.Log("Voltei pro futuro");

        // Física do futuro
        Physics.IgnoreLayerCollision(playerLayer, futureLayer, false);
        Physics.IgnoreLayerCollision(playerLayer, pastLayer, true);
        PlayerStateController.Instance.ActivateFutureLayer();
        notPlayer = 1 << pastLayer;
        realPlayer = 1 << futureLayer;

        // Visual do passado desligado
        pastCamera.enabled = false;
        SincronizarMinimapa(false);
        SincronizarBossAudio(false);
        SincronizarAmbientes(false);
        //timeDome.enabled = false;


        // Cooldown
        onCooldown = true;
        cooldownTimer = cooldown;
    }

    private void SincronizarMinimapa(bool noPassado)
    {
        if (minimapController != null)
            minimapController.DefinirLinhaTemporal(noPassado);
    }

    private void SincronizarBossAudio(bool noPassado)
    {
        if (bossPastAudio != null)
            bossPastAudio.SetTemporalActive(noPassado);

        if (bossFutureAudio != null)
            bossFutureAudio.SetTemporalActive(!noPassado);
    }

    private void SincronizarAmbientes(bool noPassado)
    {
        PararTodosAmbientes();

        int cena = SceneManager.GetActiveScene().buildIndex;

        switch (cena)
        {
            case 1:
                TocarAmbientes(noPassado
                    ? ambientePastCena1
                    : ambienteFutureCena1);
                break;

            case 2:
                TocarAmbientes(noPassado
                    ? ambientePastCena2
                    : ambienteFutureCena2);
                break;
        }
    }

    private void TocarAmbientes(string[] ambientes)
    {
        if (ambientes == null) return;

        foreach (string ambiente in ambientes)
        {
            if (!string.IsNullOrWhiteSpace(ambiente))
            {
                GCamarada.AudioManager.I?.PlayClip(ambiente, true);
            }
        }
    }

    private void PararAmbientes(string[] ambientes)
    {
        if (ambientes == null) return;

        foreach (string ambiente in ambientes)
        {
            if (!string.IsNullOrWhiteSpace(ambiente))
            {
                GCamarada.AudioManager.I?.StopClip(ambiente);
            }
        }
    }

    private void PararTodosAmbientes()
    {
        PararAmbientes(ambientePastCena1);
        PararAmbientes(ambienteFutureCena1);

        PararAmbientes(ambientePastCena2);
        PararAmbientes(ambienteFutureCena2);
    }

    private void SetMainCameraToFuture()
    {
        int pastMask = 1 << pastLayer;

        playerCamera.cullingMask &= ~pastMask;
    }

    private void UpdateTimeShader()
    {
        if (timeTravelMaterial == null || timeDomeTransform == null)
            return;

        Vector3 center = timeDomeTransform.position;

        timeTravelMaterial.SetVector("_SphereCenter", center);
        timeTravelMaterial.SetFloat("_SphereRadius",
            isTravelling ? sphereRadius : 0f);
    }

    bool CheckTravel()
    {
        if (psc.enabled) return false;
        bool notBody = layerCheckBody == null || Physics.CheckSphere(layerCheckBody.transform.position, layerCheckBody.radius, notPlayer);
        bool notFeet = layerCheckFeet == null || Physics.CheckSphere(layerCheckFeet.transform.position, layerCheckFeet.radius, notPlayer);
        bool feet = layerCheckFeet == null || Physics.CheckSphere(layerCheckFeet.transform.position, layerCheckFeet.radius, realPlayer);
        bool genericFeet = layerCheckFeet == null || Physics.CheckSphere(layerCheckFeet.transform.position, layerCheckFeet.radius, 1 << 0);
        if (notBody)
        {
            /* Collider[] hits = Physics.OverlapSphere(layerCheckBody.transform.position, layerCheckBody.radius, notPlayer);
            foreach (Collider hit in hits)
            {
                Debug.Log("Objeto encontrado: " + hit.name, hit.gameObject);
            }
            Debug.Log("Layer == null: " + layerCheckBody); */
            return false;
        }
        if (genericFeet) return true;
        if (!notFeet && feet) return false;
        return true;
    }


    public void ForceReturnToFuture()
    {
        if (!isTravelling) return;

        EndTravel(true);

        onCooldown = false;
        cooldownTimer = cooldown;
    }

    public void ResetAfterRespawn()
    {
        // Cancela qualquer bloqueio temporário
        if (blink != null)
        {
            StopCoroutine(blink);
            blink = null;
        }

        // Libera a viagem temporal
        TravelBlocked = false;

        // Reseta os estados
        isTravelling = false;
        onCooldown = false;

        GCamarada.AudioManager.I?.UpdateMusicTimeline(false);

        travelDurationTimer = travelDuration;
        cooldownTimer = cooldown;

        // Restaura a física do FUTURO
        Physics.IgnoreLayerCollision(playerLayer, futureLayer, false);
        Physics.IgnoreLayerCollision(playerLayer, pastLayer, true);

        notPlayer = 1 << pastLayer;
        realPlayer = 1 << futureLayer;

        // Restaura o estado do jogador
        if (PlayerStateController.Instance != null)
            PlayerStateController.Instance.ActivateFutureLayer();

        // Desliga a câmera do passado
        if (pastCamera != null)
            pastCamera.enabled = false;

        // Restaura tambem a linha temporal do minimapa.
        SincronizarMinimapa(false);
        SincronizarBossAudio(false);
        SincronizarAmbientes(false);

        // Reseta o shader
        if (timeTravelMaterial != null)
            timeTravelMaterial.SetFloat("_SphereRadius", 0f);

        Debug.Log("TimeTravel resetado após respawn");
    }

    private void OnDrawGizmosSelected()
    {
        if (timeDomeTransform == null) return;

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(
            timeDomeTransform.position,
            sphereRadius
        );
    }

    private void HandleSphereSize()
    {
        if (!isTravelling) return;
        if (Mouse.current == null) return;

        float scroll = Mouse.current.scroll.ReadValue().y;

        if (scroll == 0f) return;

        sphereRadius -= Mathf.Sign(scroll) * scrollSensitivity;

        sphereRadius = Mathf.Clamp(
            sphereRadius,
            minSphereRadius,
            maxSphereRadius
        );
    }
}