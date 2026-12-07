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
            tongue.animator.SetBool("Jumping", true);

            HandleRotate();
        }

        else if (waitTime <= 0)
        {
            tongue.animator.SetBool("Jumping", false);
            if (tongue.animator.GetCurrentAnimatorStateInfo(0).IsName("Idle")) Lick();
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

    public void HandleRotate()
    {
        Quaternion target = Quaternion.LookRotation(correctAim);
//        Debug.Log("rotation: " + frog.transform.rotation + "\nnew rotation: " + Quaternion.RotateTowards(frog.transform.rotation, target, frog.rotationSpeed * Time.deltaTime));
        frog.transform.rotation = Quaternion.RotateTowards(frog.transform.rotation, target, frog.rotationSpeed * Time.deltaTime);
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
