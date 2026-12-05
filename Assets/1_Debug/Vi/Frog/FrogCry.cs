using UnityEngine;

public class FrogCry : IFrogState
{
    Frog frog;
    TongueController tongue;
    EartquakeController cry;
    bool isCrying = false;

    public FrogCry(Frog frog)
    {
        this.frog = frog;
        tongue = frog.tongue;
        cry = frog.cry;
        isCrying = false;
    }

    public void Enter()
    {

        tongue.animator.SetBool("Crying", true);
        
    }

    public void Process()
    {
        if (!isCrying && tongue.animator.GetCurrentAnimatorStateInfo(0).IsName("Cry")) 
        {
            cry.StartAutoEarthquakes();
            isCrying = true;
        }
    }

    public void Exit()
    {
        tongue.animator.SetBool("Crying", false);
        if (isCrying) cry.StopEarthquakes();
    }
}
