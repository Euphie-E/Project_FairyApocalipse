using Unity.VisualScripting;
using UnityEngine;

public class PlayerAnimatorController : MonoBehaviour
{
    private static readonly int SwingDirHash = Animator.StringToHash("SwingDir");
    public Animator animator;

    private PlayerMovement movement;
    private PlayerCutsceneMovement cutsceneMovement;
    private PlayerSwingController swing;

    private void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        cutsceneMovement = GetComponent<PlayerCutsceneMovement>();
        swing = GetComponent<PlayerSwingController>();
    }

    [SerializeField] float dumpTime = 0.5f;
    private void Update()
    {
        //if (movement.enabled) UpdateMovementAnimation();

        //else if (swing.enabled) UpdateSwingAnimation();

        float speed;
        if (movement.enabled == true)
        {
            speed = movement.horizontalVelocity.magnitude;
        }   
        else
        {
            speed = 0;
        }

        bool isGrounded = false;
        if (PlayerStateController.Instance.currentPlayerState == PlayerStateController.PlayerState.Walking)
            isGrounded = movement.animatorGrounded;
        else if (PlayerStateController.Instance.currentPlayerState == PlayerStateController.PlayerState.Cutscene)
            isGrounded = true;
        bool isSwinging = swing.isSwinging;
        float swingDir = swing.swingDir;

        //animator.SetBool("isAnimatorWorking", true);
        animator.SetFloat("Speed", speed, 0.1f, Time.deltaTime);
        animator.SetFloat("VerticalSpeed", movement.verticalVelocity, 0.1f, Time.deltaTime);
        animator.SetBool("isGrounded", isGrounded);
        animator.SetBool("isSwinging", isSwinging);

        if (isSwinging)
        {
            if (Vector3.Dot(swing.currentBar.transform.forward, movement.transform.forward) < 0)
                swingDir = -swingDir;

            if (swingDir == 0 && animator.GetFloat(SwingDirHash) < 0.1f && animator.GetFloat(SwingDirHash) > -0.1f)
                animator.SetFloat(SwingDirHash, swingDir);
            else animator.SetFloat(SwingDirHash, swingDir, dumpTime, Time.deltaTime);
        }
    }

    private void LateUpdate()
    {
        animator.ResetTrigger("Jump");
    }

    public void PlayJump()
    {
        animator.SetTrigger("Jump");
    }

    public void PlayDash()
    {
        animator.SetTrigger("Dash");
    }
}
