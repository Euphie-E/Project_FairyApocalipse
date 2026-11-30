using UnityEngine;

public class Drown : MonoBehaviour
{

    void OnTriggerEnter(Collider other)
    {
        if(other.CompareTag("Player"))
        other.GetComponent<PlayerDeathController>().Drown();
    }
    void OnTriggerStay(Collider other)
    {
        if(other.CompareTag("Player"))
        other.GetComponent<PlayerDeathController>().Drown();
    }
}
