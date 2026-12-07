using UnityEngine;

public class TongueController : MonoBehaviour
{
    public Frog frog;
    public Animator animator;
    [SerializeField] Transform tongueBase;
    [SerializeField] Transform[] bones;
    [SerializeField] float maxRange;
    public float lickInterval;
    [SerializeField] float lickDuration;
    [SerializeField] float returnDuration;
    private Vector3 direction;
    public bool isLicking = false;
    private bool isGoing = false;

    float progress = 0;
    
    private Vector3[] targetPositions;
    private Vector3[] originalPositions;

    [Header("Audio")]
    [SerializeField] private FrogAudioController frogAudio;

    void Start()
    {
        frog = GetComponent<Frog>();
        originalPositions = new Vector3[bones.Length];
        targetPositions = new Vector3[bones.Length];

        if (frogAudio == null)
            frogAudio = GetComponent<FrogAudioController>();

        for (int i = 0; i < bones.Length; i++)
        {
            originalPositions[i] = bones[i].position;
        }
    }

    public void StartLick()
    {
        if (isLicking) return;
        //transform.rotation = Quaternion.LookRotation(frog.player.position - transform.position);
        direction = (frog.player.position - tongueBase.position).normalized;
        
        /* Debug.Log("player position: " + frog.player.position);
        Debug.Log("Direction: " + direction); */

        //CalculateTargetPositions(frog.player);

        for (int i = 0; i < bones.Length; i++)
        {
            originalPositions[i] = bones[i].position;
        }
        
        for (int i = 0; i < bones.Length; i++)
        {
            float t = (float)i / (bones.Length - 1);

            targetPositions[i] = tongueBase.position + direction * maxRange * t;
        }

        progress = 0f;

        frogAudio?.PlayTonguePrepare();

        animator.SetTrigger("Lick");
        isLicking = true;
        //isGoing = true;
    }

    public void Go()
    {
        Debug.Log("zerei");
        animator.speed = 0f;
        isGoing = true;

        frogAudio?.PlayTongueExtend();
    }

    /* private void CalculateTargetPositions(Transform player)
    {
        targetPositions = new Vector3[bones.Length];

        Vector3 direction = (player.position - tongueBase.position).normalized;

        transform.rotation = Quaternion.LookRotation(direction);

        for (int i = 0; i < bones.Length; i++)
        {
            float t = (float)i / (bones.Length - 1);

            targetPositions[i] = tongueBase.position + direction * maxRange * t;
        }
    } */


    void Update()
    {
//        Debug.Log(animator.speed);
        if (isLicking/*  && animator.GetCurrentAnimatorStateInfo(0).IsName("Lick") */) 
        {
            if (isGoing)
            {
                progress += Time.deltaTime / lickDuration;
                progress = Mathf.Clamp01(progress);

                for (int i = 0; i < bones.Length; i++)
                {
                    bones[i].position = Vector3.Lerp(originalPositions[i], targetPositions[i], progress);
                }

                if (progress >= 1f)
                {
                    isGoing = false;

                    frogAudio?.PlayTongueRetract();
                }

                /* Debug.Log("progress: " + progress); */
            }

            else
            {
                progress -= Time.deltaTime / returnDuration;
                progress = Mathf.Clamp01(progress);

                for (int i = 0; i < bones.Length; i++)
                {
                    bones[i].position = Vector3.Lerp(originalPositions[i], targetPositions[i], progress);
                }

                if (progress <= 0.05f)
                {
                    Debug.Log("voltei");
                    animator.speed = 1f;
                }
            }
        }
    }

    /* private void MoveBones(Vector3[] positions, float progress)
    {
        for (int i = 0; i < bones.Length; i++)
        {
            bones[i].position = Vector3.Lerp(originalPositions[i], positions[i], progress);
        }
    } */

    public void EndLick()
    {
        isLicking = false;
    }

    public void OnCollision()
    {
        if (isGoing == true)
        {
            isGoing = false;

            frogAudio?.PlayTongueImpactThenRetract();
        }
    }

    void OnDrawGizmos()
    {
        #if UNITY_EDITOR
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, maxRange);
        #endif

        //if (targetPositions.Length > 1) Gizmos.DrawLine(targetPositions[0], targetPositions[targetPositions.Length-1]);
    }
}
