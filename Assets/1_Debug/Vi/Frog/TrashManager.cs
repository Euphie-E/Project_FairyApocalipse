using System;
using UnityEngine;

public class TrashManager : MonoBehaviour
{
    int piles = 3;

    public void DestroyPile(GameObject trashEffects)
    {
        piles--;
        trashEffects.SetActive(false);
        
        if (piles <= 0)
        {
            //TransitionController.instance.Epside(0);
            CutsceneManager.Instance.PlayCutscene(CutsceneManager.CutsceneType.Ending);
        }
    }
}
