using UnityEngine;

public class WeakSpot : MonoBehaviour
{
    [SerializeField] Trash trash;
    bool takedDamage = false;

    public void TakeDamage()
    {
        //Debug.Log("tomei mas meu takedamaged é: " + takedDamage);
        if (!takedDamage)
        {
            trash.TakeDamage();
            Destroy(gameObject);
        }
    }
}
