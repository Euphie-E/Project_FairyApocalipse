using UnityEngine;

public class BossAudioController : MonoBehaviour
{
    [Header("Boca")]
    [SerializeField] private AudioSource mouthOneShot;
    [SerializeField] private AudioSource mouthLoop;

    [Header("Caudas")]
    [SerializeField] private AudioSource tailCenter;
    [SerializeField] private AudioSource tailLeft;
    [SerializeField] private AudioSource tailRight;

    [Header("Patas")]
    [SerializeField] private AudioSource pawLeft;
    [SerializeField] private AudioSource pawRight;

    [Header("Audio Clips")]
    [SerializeField] private AudioClip weakGrowl;
    [SerializeField] private AudioClip strongGrowl;
    [SerializeField] private AudioClip tailImpactClip;
    [SerializeField] private AudioClip pawImpactClip;
    [SerializeField] private AudioClip sleepingClip;
    [SerializeField] private AudioClip angryIdleClip;

    [Header("Volumes")]
    [Range(0f, 1f)]
    [SerializeField] private float growlVolume = 1f;

    [Range(0f, 1f)]
    [SerializeField] private float tailVolume = 1f;

    [Range(0f, 1f)]
    [SerializeField] private float pawVolume = 1f;

    [Range(0f, 1f)]
    [SerializeField] private float sleepingVolume = 0.7f;

    [Range(0f, 1f)]
    [SerializeField] private float idleVolume = 0.7f;

    [Header("Estado Inicial")]
    [SerializeField] private bool startsSleeping;
    [SerializeField] private bool temporalActive;

    private AudioClip currentLoop;
    private float currentLoopVolume;

    private void Awake()
    {
        currentLoop = startsSleeping
            ? sleepingClip
            : angryIdleClip;

        currentLoopVolume = startsSleeping
            ? sleepingVolume
            : idleVolume;
    }

    private void OnEnable()
    {
        RefreshLoop();
    }

    // =========================
    // ROSNADOS
    // =========================

    public void PlayWeakGrowl()
    {
        PlaySound(mouthOneShot, weakGrowl, growlVolume);
    }

    public void PlayStrongGrowl()
    {
        PlaySound(mouthOneShot, strongGrowl, growlVolume);
    }

    // =========================
    // CAUDAS
    // =========================

    public void PlayTailCenter()
    {
        PlaySound(tailCenter, tailImpactClip, tailVolume);
    }

    public void PlayTailLeft()
    {
        PlaySound(tailLeft, tailImpactClip, tailVolume);
    }

    public void PlayTailRight()
    {
        PlaySound(tailRight, tailImpactClip, tailVolume);
    }

    public void PlayAllTails()
    {
        PlayTailCenter();
        PlayTailLeft();
        PlayTailRight();
    }

    // =========================
    // PATAS
    // =========================

    public void PlayPawLeft()
    {
        PlaySound(pawLeft, pawImpactClip, pawVolume);
    }

    public void PlayPawRight()
    {
        PlaySound(pawRight, pawImpactClip, pawVolume);
    }

    public void PlayBothPaws()
    {
        PlayPawLeft();
        PlayPawRight();
    }

    // =========================
    // SONS CONTINUOS
    // =========================

    public void PlaySleeping()
    {
        currentLoop = sleepingClip;
        currentLoopVolume = sleepingVolume;

        RefreshLoop();
    }

    public void PlayAngryIdle()
    {
        currentLoop = angryIdleClip;
        currentLoopVolume = idleVolume;

        RefreshLoop();
    }

    public void StopAmbient()
    {
        currentLoop = null;

        RefreshLoop();
    }

    // =========================
    // VIAGEM TEMPORAL
    // =========================

    public void SetTemporalActive(bool active)
    {
        temporalActive = active;

        if (active)
            RefreshLoop();
        else
            StopAllSounds();
    }

    // =========================
    // CONTROLE INTERNO
    // =========================

    private void PlaySound(
    AudioSource source,
    AudioClip clip,
    float volume)
    {
        Debug.Log($"[BossAudio] Evento recebido: {gameObject.name}");

        if (!temporalActive)
        {
            Debug.LogWarning("[BossAudio] Linha temporal inativa!");
            return;
        }

        if (!isActiveAndEnabled)
        {
            Debug.LogWarning("[BossAudio] Controller desativado!");
            return;
        }

        if (source == null)
        {
            Debug.LogError("[BossAudio] Audio Source ausente!");
            return;
        }

        if (clip == null)
        {
            Debug.LogError("[BossAudio] Audio Clip ausente!");
            return;
        }

        source.PlayOneShot(clip, volume);

        Debug.Log($"[BossAudio] Reproduzindo: {clip.name}");
    }

    [ContextMenu("TESTAR AUDIO DO BOSS")]
    private void TestarAudio()
    {
        PlayWeakGrowl();
        PlayStrongGrowl();
        PlayTailCenter();
        PlayPawLeft();
    }
    private void RefreshLoop()
    {
        if (mouthLoop == null)
            return;

        if (!temporalActive || currentLoop == null
            || !isActiveAndEnabled)
        {
            mouthLoop.Stop();
            return;
        }

        mouthLoop.volume = currentLoopVolume;

        if (mouthLoop.clip == currentLoop
            && mouthLoop.isPlaying)
            return;

        mouthLoop.Stop();
        mouthLoop.clip = currentLoop;
        mouthLoop.loop = true;
        mouthLoop.Play();
    }

    private void StopAllSounds()
    {
        StopSource(mouthOneShot);
        StopSource(mouthLoop);

        StopSource(tailCenter);
        StopSource(tailLeft);
        StopSource(tailRight);

        StopSource(pawLeft);
        StopSource(pawRight);
    }

    private void StopSource(AudioSource source)
    {
        if (source != null)
            source.Stop();
    }

    private void OnDisable()
    {
        StopAllSounds();
    }
}