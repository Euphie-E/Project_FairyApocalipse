using UnityEngine;
using UnityEngine.VFX;
using System.Collections;

public class ProximityVFXController : MonoBehaviour
{
    [Header("VFX")]
    [SerializeField] private GameObject vfxObject;

    [Header("Configurações")]
    [SerializeField] private float disableDelay = 2f;

    private VisualEffect visualEffect;
    private ParticleSystem particleEffect;
    private Coroutine disableCoroutine;

    private void Awake()
    {
        if (vfxObject == null)
            vfxObject = gameObject;

        visualEffect = vfxObject.GetComponent<VisualEffect>();
        particleEffect = vfxObject.GetComponent<ParticleSystem>();

        vfxObject.SetActive(false);
    }

    public void ActivateVFX()
    {
        if (disableCoroutine != null)
        {
            StopCoroutine(disableCoroutine);
            disableCoroutine = null;
        }

        if (!vfxObject.activeSelf)
        {
            vfxObject.SetActive(true);

            if (visualEffect != null)
                visualEffect.Play();

            if (particleEffect != null)
                particleEffect.Play();
        }
    }

    public void DeactivateVFX()
    {
        if (disableCoroutine != null)
            StopCoroutine(disableCoroutine);

        disableCoroutine = StartCoroutine(DisableAfterDelay());
    }

    private IEnumerator DisableAfterDelay()
    {
        yield return new WaitForSeconds(disableDelay);

        if (visualEffect != null)
            visualEffect.Stop();

        if (particleEffect != null)
            particleEffect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        vfxObject.SetActive(false);

        disableCoroutine = null;
    }
}
