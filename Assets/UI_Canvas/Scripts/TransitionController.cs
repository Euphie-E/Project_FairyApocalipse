using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class TransitionController : MonoBehaviour
{
    public static TransitionController instance;
    [SerializeField] Animator transition;
    [SerializeField] Animator loadingAnim;
    void Start()
    {
        if (instance == null)
        {
            instance = this;
            //DontDestroyOnLoad(this);
        }
        else
        {
            Destroy(gameObject);
        }
        Time.timeScale = 1f;
        SceneManager.sceneLoaded += End;
    }

    void Awake()
    {
        Time.timeScale = 1f;
        if(SceneManager.GetActiveScene().buildIndex == 0)
        {
            Cursor.visible= true;
            Cursor.lockState = CursorLockMode.None;
        }
    }

    void End(Scene scene, LoadSceneMode loaded){
        if(SceneManager.GetActiveScene().buildIndex == 0)
        {
            return;
        }
        transition.SetTrigger("Start");
        loadingAnim.SetTrigger("Start");
    }
    public void NextLevel()
    {
        if(DataManager.GetI() != null && SceneManager.GetActiveScene().buildIndex == 1)
           DataManager.GetI().complete[0]=true;
        if(DataManager.GetI() != null && SceneManager.GetActiveScene().buildIndex == 2)
           DataManager.GetI().complete[1]=true;
        //transition.SetTrigger("End");
        //SceneManager.LoadSceneAsync(SceneManager.GetActiveScene().buildIndex + 1);
        StartCoroutine(LoadScene());    
    }

    IEnumerator LoadScene()
    {
        transition.SetTrigger("End");
        loadingAnim.SetTrigger("End");
        yield return new WaitForSeconds(1);
        SceneManager.LoadSceneAsync(SceneManager.GetActiveScene().buildIndex + 1);
        //transition.SetTrigger("Start");
    }

    public int scene;
    public void Epside(int scene)
    {
        if(DataManager.GetI() != null && SceneManager.GetActiveScene().buildIndex == 1)
           DataManager.GetI().complete[0]=true;
        if(DataManager.GetI() != null && SceneManager.GetActiveScene().buildIndex == 2)
           DataManager.GetI().complete[1]=true;
        StartCoroutine(LoadEpsiode(scene));
    }

    IEnumerator LoadEpsiode(int index)
    {
        transition.SetTrigger("End");
        loadingAnim.SetTrigger("End");
        yield return new WaitForSeconds(1);
        SceneManager.LoadSceneAsync(index);
        //transition.SetTrigger("Start");
        //wloadingAnim.SetTrigger("Start");
    }

    public void Quit()
    {
        Debug.Log("Fechou");
        Application.Quit();
    }
}
