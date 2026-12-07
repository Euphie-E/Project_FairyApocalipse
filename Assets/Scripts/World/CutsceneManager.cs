using System.Collections;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

public class CutsceneManager : MonoBehaviour
{
    public TimeTravel timeTravel;
    public static CutsceneManager Instance;
    public bool startCutscene = true;
    [SerializeField] private Animator girlAnimator;

    [Header("Starting")]
    [SerializeField] private PlayableDirector startingCutscene;

    [Header("MidGame")]
    [SerializeField] private PlayableDirector[] midgameCutscenes;

    [Header("Ending")]
    [SerializeField] private PlayableDirector endingCutscene;

    public enum CutsceneType
    {
        Starting,
        Midgame,
        Ending
    }

    void Start()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);

        if (startingCutscene)
            PlayStartingCutscene();
    }

    void PlayStartingCutscene()
    {
        CutsceneStartSettings();

        if (startingCutscene == null)
            return;

        startingCutscene.Play();
    }

    void PlayEndingCutscene()
    {
        CutsceneStartSettings();

        if (endingCutscene == null)
            return;

        endingCutscene.Play();
    }

    public void PlayCutscene(int cutsceneID)
    {
        CutsceneStartSettings();

        if (cutsceneID < 0 || cutsceneID >= midgameCutscenes.Length)
            return;

        midgameCutscenes[cutsceneID].Play();

        girlAnimator.SetBool("isGrounded", true);
    }

    public void PlayCutscene(CutsceneType type)
    {
        CutsceneStartSettings();

        switch (type)
        {
            case CutsceneType.Starting:
                PlayStartingCutscene();
                break;
            case CutsceneType.Ending:
                if (SceneManager.GetActiveScene().name == "01Spring")
                    StartCoroutine(FinalCutscene());
                else
                    StartCoroutine(FinalCutscene2());
                break;
        }

        girlAnimator.SetBool("isGrounded", true);
    }

    private void CutsceneStartSettings()
    {
        PlayerStateController.Instance.StartCutsceneState();

        if (timeTravel.isTravelling)
        {
            timeTravel.ForceReturnToFuture();
            timeTravel.SetTravelBlocked(true);
        }
            
    }

    public void EndCutscene()
    {
        PlayerStateController.Instance.StartMovement();
        PlayerStateController.Instance.StopCutsceneState();
        timeTravel.SetTravelBlocked(false);
    }

    IEnumerator FinalCutscene()
    {
        PlayEndingCutscene();

        yield return new WaitForSeconds(19f);

        TransitionController.instance.NextLevel();
    }

    IEnumerator FinalCutscene2()
    {
        PlayEndingCutscene();

        yield return new WaitForSeconds(22f);

        TransitionController.instance.Epside(0);
    }
}
