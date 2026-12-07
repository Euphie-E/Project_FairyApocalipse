using System.Collections;
using UnityEngine;

public class FrogAudioController : MonoBehaviour
{
    [Header("Audio Sources")]
    [SerializeField] private AudioSource mouthSource;
    [SerializeField] private AudioSource tongueSource;
    [SerializeField] private AudioSource rainSource;

    [Header("Cry Attack")]
    [SerializeField] private AudioClip cry;
    [SerializeField] private AudioClip rain;

    [Header("Tongue Attack")]
    [SerializeField] private AudioClip tonguePrepare;
    [SerializeField] private AudioClip tongueExtend;
    [SerializeField] private AudioClip tongueImpact;
    [SerializeField] private AudioClip tongueRetract;

    [Header("Cry Volumes")]
    [Range(0f, 1f)] public float cryVolume = 1f;
    [Range(0f, 1f)] public float rainVolume = 0.6f;

    [Header("Tongue Volumes")]
    [Range(0f, 1f)] public float prepareVolume = 1f;
    [Range(0f, 1f)] public float extendVolume = 1f;
    [Range(0f, 1f)] public float impactVolume = 1f;
    [Range(0f, 1f)] public float retractVolume = 1f;

    // =========================
    // IDLE - PASSADO E FUTURO
    // =========================

    [Header("Idle - Time Travel")]
    [SerializeField] private TimeTravel timeTravel;
    [SerializeField] private bool enableIdle = true;

    [Header("Idle - Past")]
    [SerializeField] private AudioSource pastIdleSource;
    [SerializeField] private AudioClip pastIdleClip;

    [Range(0f, 1f)]
    [SerializeField] private float pastIdleVolume = 0.6f;

    [Header("Idle - Future")]
    [SerializeField] private AudioSource futureIdleSource;
    [SerializeField] private AudioClip futureIdleClip;

    [Range(0f, 1f)]
    [SerializeField] private float futureIdleVolume = 0.8f;

    [Header("Idle - Interval")]
    [Min(0.1f)]
    [SerializeField] private float minIdleInterval = 4f;

    [Min(0.1f)]
    [SerializeField] private float maxIdleInterval = 8f;

    [Min(0f)]
    [SerializeField] private float timelineChangeDelay = 0.5f;

    private Coroutine tongueSequence;

    private float idleTimer;
    private bool lastTimeline;

    private void Start()
    {
        if (timeTravel == null)
        {
            timeTravel = FindFirstObjectByType<TimeTravel>();
        }

        if (timeTravel == null)
        {
            Debug.LogWarning(
                "[FrogAudio] TimeTravel nao encontrado. " +
                "Idle utilizara o futuro."
            );
        }

        lastTimeline = IsPast();
        idleTimer = 1f;
    }

    private void OnEnable()
    {
        idleTimer = 1f;
    }

    private void Update()
    {
        HandleIdle();
    }

    // =========================
    // CONTROLE DO IDLE
    // =========================

    private bool IsPast()
    {
        return timeTravel != null &&
               timeTravel.isTravelling;
    }

    private void HandleIdle()
    {
        if (!enableIdle)
        {
            StopIdle();
            return;
        }

        bool isPast = IsPast();

        // MUDOU DE LINHA TEMPORAL
        if (isPast != lastTimeline)
        {
            StopIdle();

            lastTimeline = isPast;
            idleTimer = timelineChangeDelay;
        }

        // NAO REPRODUZIR IDLE DURANTE
        // OS SONS DOS ATAQUES
        if (IsAttackAudioPlaying())
        {
            StopIdle();
            return;
        }

        AudioSource source = isPast
            ? pastIdleSource
            : futureIdleSource;

        AudioClip clip = isPast
            ? pastIdleClip
            : futureIdleClip;

        float volume = isPast
            ? pastIdleVolume
            : futureIdleVolume;

        if (source == null || !source.isActiveAndEnabled)
            return;

        // Permite utilizar o clip do Audio Source
        if (clip == null)
            clip = source.clip;

        if (clip == null)
            return;

        // Esperar o audio anterior terminar
        if (source.isPlaying)
            return;

        idleTimer -= Time.deltaTime;

        if (idleTimer > 0f)
            return;

        source.loop = false;
        source.spatialBlend = 1f;

        source.PlayOneShot(clip, volume);

        ResetIdleTimer();
    }

    private bool IsAttackAudioPlaying()
    {
        return
            (mouthSource != null && mouthSource.isPlaying) ||
            (tongueSource != null && tongueSource.isPlaying) ||
            (rainSource != null && rainSource.isPlaying) ||
            tongueSequence != null;
    }

    private void ResetIdleTimer()
    {
        float minimum = Mathf.Max(0.1f, minIdleInterval);
        float maximum = Mathf.Max(minimum, maxIdleInterval);

        idleTimer = Random.Range(minimum, maximum);
    }

    private void SuspendIdle()
    {
        StopIdle();
        ResetIdleTimer();
    }

    public void StopIdle()
    {
        if (pastIdleSource != null &&
            pastIdleSource.isPlaying)
        {
            pastIdleSource.Stop();
        }

        if (futureIdleSource != null &&
            futureIdleSource.isPlaying)
        {
            futureIdleSource.Stop();
        }
    }

    public void SetIdleActive(bool active)
    {
        enableIdle = active;

        if (!active)
            StopIdle();
        else
            idleTimer = 0.5f;
    }

    // =========================
    // CHORO
    // =========================

    public void PlayCry()
    {
        SuspendIdle();

        PlayOneShot(mouthSource, cry, cryVolume);
    }

    // =========================
    // CHUVA
    // =========================

    [ContextMenu("TESTAR RAIN")]
    public void StartRain()
    {
        if (rainSource == null)
        {
            Debug.LogError(
                "[FrogAudio] Rain Source ausente!"
            );

            return;
        }

        AudioClip clip = rain != null
            ? rain
            : rainSource.clip;

        if (clip == null)
        {
            Debug.LogError(
                "[FrogAudio] Rain Clip ausente!"
            );

            return;
        }

        SuspendIdle();

        rainSource.Stop();

        rainSource.clip = clip;
        rainSource.volume = rainVolume;
        rainSource.spatialBlend = 0f;
        rainSource.loop = true;
        rainSource.mute = false;

        rainSource.Play();

        Debug.Log("[FrogAudio] Rain iniciado: "
            + rainSource.isPlaying);
    }

    [ContextMenu("PARAR RAIN")]
    public void StopRain()
    {
        if (rainSource != null)
        {
            rainSource.Stop();

            Debug.Log("[FrogAudio] Rain encerrado");
        }
    }

    // =========================
    // LINGUADA
    // =========================

    public void PlayTonguePrepare()
    {
        SuspendIdle();

        PlayOneShot(
            mouthSource,
            tonguePrepare,
            prepareVolume
        );
    }

    public void PlayTongueExtend()
    {
        SuspendIdle();

        CancelTongueSequence();

        PlayTongue(
            tongueExtend,
            extendVolume
        );
    }

    public void PlayTongueRetract()
    {
        SuspendIdle();

        CancelTongueSequence();

        PlayTongue(
            tongueRetract,
            retractVolume
        );
    }

    public void PlayTongueImpactThenRetract()
    {
        SuspendIdle();

        CancelTongueSequence();

        if (PlayTongue(tongueImpact, impactVolume))
        {
            tongueSequence = StartCoroutine(
                RetractAfterImpact()
            );
        }
        else
        {
            PlayTongueRetract();
        }
    }

    private IEnumerator RetractAfterImpact()
    {
        yield return null;

        while (tongueSource != null &&
               tongueSource.isPlaying)
        {
            yield return null;
        }

        PlayTongue(tongueRetract, retractVolume);

        tongueSequence = null;
    }

    // =========================
    // CONTROLE INTERNO
    // =========================

    private void PlayOneShot(
        AudioSource source,
        AudioClip clip,
        float volume)
    {
        if (!isActiveAndEnabled ||
            source == null || clip == null)
            return;

        source.PlayOneShot(clip, volume);
    }

    private bool PlayTongue(
        AudioClip clip,
        float volume)
    {
        if (!isActiveAndEnabled ||
            tongueSource == null)
            return false;

        tongueSource.Stop();

        if (clip == null)
            return false;

        tongueSource.clip = clip;
        tongueSource.volume = volume;
        tongueSource.loop = false;
        tongueSource.Play();

        return true;
    }

    private void CancelTongueSequence()
    {
        if (tongueSequence == null)
            return;

        StopCoroutine(tongueSequence);
        tongueSequence = null;
    }

    public void StopAllSounds()
    {
        CancelTongueSequence();

        if (mouthSource != null)
            mouthSource.Stop();

        if (tongueSource != null)
            tongueSource.Stop();

        StopRain();
        StopIdle();
        ResetIdleTimer();
    }

    private void OnDisable()
    {
        StopAllSounds();
    }
}