
using UnityEngine;

public class GnomeCollectible : MonoBehaviour
{
    [Header("Identificacao")]
    [SerializeField, Range(1, 14)]
    private int gnomeId = 1;
    bool cl;

    private void Start()
    {
        cl = DataManager.GetI()?.gnomes[gnomeId-1] ?? false;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        // Registra a coleta apenas uma vez.
        if (!cl)
        {
            if(DataManager.GetI() != null)
                DataManager.GetI().gnomes[gnomeId-1] = true;  
            // Exibe a contagem da fase.
            if (GnomeCollectionNotice.Instance != null)
            {
                GnomeCollectionNotice.Instance
                    .ShowCollected(gnomeId);
            }
            if (GnomeHUD.Self != null)
            {
                GnomeHUD.Self.RefreshHUD();
            }
        }
        GCamarada.AudioManager.I?.PlayClip("gnomio");
        gameObject.SetActive(false);
    }
}
