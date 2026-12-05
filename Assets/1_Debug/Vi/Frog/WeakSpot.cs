using UnityEngine;

public class WeakSpot : MonoBehaviour
{
    [SerializeField] Trash trash;
    bool takedDamage = false;

    public void TakeDamage()
    {
        if (!takedDamage)
        {
            trash.TakeDamage();
            Destroy(gameObject);
        }
    }
}
