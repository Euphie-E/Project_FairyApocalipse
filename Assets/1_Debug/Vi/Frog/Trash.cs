using UnityEngine;

public class Trash : MonoBehaviour
{
    [SerializeField] TrashManager manager;
    [SerializeField] int life = 3;
    [SerializeField] GameObject[] pileStates;
    [SerializeField] TrashStateEffects[] pileStatesEffects;
    [SerializeField] GameObject trashAura;
    [SerializeField] GameObject LickArea;

    public bool IsAlive => life > 0;

    void Start()
    {
        if (life != pileStates.Length) Debug.LogError("Número de estados do lixo errado");
        
        pileStatesEffects = new TrashStateEffects[pileStates.Length];

        for (int i = 0; i < pileStates.Length; i++)
        {
            pileStates[i].SetActive(false);
            pileStatesEffects[i] = pileStates[i].GetComponent<TrashStateEffects>();
        }

        pileStates[life - 1].SetActive(true);
    }

    public void TakeDamage()
    {
        //Debug.Log("Começou a tomar dano e tinha " + life + " de vida");
        if (life < 0) return;

        //Debug.Log("Continuou a tomar dano e tenho " + life + " de vida");

        life--;

        if (life > 0)
        {
            pileStates[life].SetActive(false);
            pileStatesEffects[life]?.PlayEffects();

            pileStates[life - 1]?.SetActive(true);
        }

        else
        {
            pileStates[life].SetActive(false);
            pileStatesEffects[life]?.PlayEffects();
            
            if (LickArea != null) LickArea.SetActive(false);

            if (manager != null) manager.DestroyPile(trashAura);
        }
    }
}