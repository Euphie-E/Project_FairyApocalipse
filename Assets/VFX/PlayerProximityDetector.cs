
using UnityEngine;

public class PlayerProximityDetector : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        if(other.CompareTag("VFX"))
        {
            
        ProximityVFXController vfx = other.GetComponentInParent<ProximityVFXController>();

        if (vfx != null)
            vfx.ActivateVFX();
    }
        }

    private void OnTriggerExit(Collider other)
    {
        if(other.CompareTag("VFX"))
        {
            
        ProximityVFXController vfx = other.GetComponentInParent<ProximityVFXController>();

        if (vfx != null)
            vfx.DeactivateVFX();
        }
    }
}
