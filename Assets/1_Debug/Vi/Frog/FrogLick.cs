using Unity.Mathematics;
using UnityEngine;

public class FrogLick : IFrogState
{
    Frog frog;
    TongueController tongue;
    float waitTime;
    Vector3 correctAim;
    bool rotating = false;

    public FrogLick(Frog frog)
    {
        this.frog = frog;
        tongue = frog.tongue;
        //waitTime = tongue.inter;
    }

    public void Enter()
    {

        waitTime = tongue.lickInterval;
    }

    public void Process()
    {
        if (frog.tongue.isLicking) return;

        

        if (waitTime > 0 && !tongue.isLicking)
        {
            waitTime -= Time.deltaTime;
        }

        if (!CheckAim())
        {
            PlayRotate();
            //tongue.transform.rotation = Quaternion.LookRotation(frog.player.position - tongue.transform.position);
        }

        else if (waitTime <= 0)
        {
            Lick();
        }
    }

    public bool CheckAim()
    {
        Vector3 frogAim = frog.transform.forward;
        frogAim.y = 0;
        frogAim.Normalize();

        correctAim = frog.player.transform.position - frog.transform.position;
        correctAim.y = 0;
        correctAim.Normalize();
        
        return math.dot(frogAim, correctAim.normalized) > 0.99996f;
    }

    public void PlayRotate()
    {
        tongue.animator.SetBool("rotating", true);
    }

    public void Lick()
    {
        tongue.StartLick();
        waitTime = tongue.lickInterval;
    }

    public void Exit()
    {
        
    }
}
