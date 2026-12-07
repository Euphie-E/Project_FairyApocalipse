using UnityEngine;

public class FairyAmberPickup : MonoBehaviour
{
    [Header("Objetos")]
    [SerializeField] private GameObject amber;
    [SerializeField] private GameObject fairy;

    [Header("Time Travel")]
    [SerializeField] private TimeTravel timeTravel;

    public bool collected = false;

    void Start()
    {
        timeTravel = LevelManager.Get().Player.GetComponent<TimeTravel>();
        fairy = LevelManager.Get().Player.transform.parent.GetChild(0).gameObject;
        timeTravel.hasFairy = false;
        if (fairy != null)
            fairy.SetActive(false);

        if (amber != null)
            amber.SetActive(true);
    }
    void TocarAudio()
    {
        GCamarada.AudioManager.I?.PlayClip("fadinha uiui2");
    }

    private void OnTriggerEnter(Collider other)
    {
        GCamarada.AudioManager.I?.PlayClip("ambar");
        if (collected) return;
        if (other.CompareTag("Player"))
        {
            Collect(timeTravel);  
        }
        GCamarada.AudioManager.I?.PlayClip("fadinha uiui");
        Invoke("TocarAudio", 2f);
    }

    public void Collect(TimeTravel player)
    {
        collected = true;

        // Libera a viagem no tempo
        player.CollectFairy();

        // Ativa a fada
        if (fairy != null)
            fairy.SetActive(true);

        // Desativa o �mbar
        if (amber != null)
            amber.SetActive(false);

        Debug.Log("Fada libertada do �mbar!");
    }
}
