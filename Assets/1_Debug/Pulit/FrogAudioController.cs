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

    private Coroutine tongueSequence;

    // =========================
    // CHORO
    // =========================

    public void PlayCry()
    {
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
            Debug.LogError("[FrogAudio] Rain Source ausente!");
            return;
        }

        AudioClip clip = rain != null
            ? rain
            : rainSource.clip;

        if (clip == null)
        {
            Debug.LogError("[FrogAudio] Rain Clip ausente!");
            return;
        }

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
        PlayOneShot(
            mouthSource,
            tonguePrepare,
            prepareVolume
        );
    }

    public void PlayTongueExtend()
    {
        CancelTongueSequence();

        PlayTongue(
            tongueExtend,
            extendVolume
        );
    }

    public void PlayTongueRetract()
    {
        CancelTongueSequence();

        PlayTongue(
            tongueRetract,
            retractVolume
        );
    }

    public void PlayTongueImpactThenRetract()
    {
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
    }

    private void OnDisable()
    {
        StopAllSounds();
    }
}