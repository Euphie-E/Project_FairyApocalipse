using UnityEngine;
using UnityEngine.SceneManagement;

public class InitialMenuController : MonoBehaviour
{
    public TransitionController transition;
    public GameObject[] blockLevel;
    public void Start()
    {
        if(DataManager.GetI() != null && DataManager.GetI().complete[0])
            blockLevel[0].SetActive(false);
        transition = FindFirstObjectByType<TransitionController>();
    }
    public void Play()
    {
        Debug.Log("Jogar");
        transition.NextLevel();
    }

    public void Quit()
    {
        Debug.Log("Fechou");
        Application.Quit();
    }
}
