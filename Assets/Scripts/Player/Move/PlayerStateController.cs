using NUnit.Framework;
using System.Collections.Generic;
using Unity.Cinemachine;
using Unity.VisualScripting;
using UnityEngine;

public class PlayerStateController : MonoBehaviour
{
    public static PlayerStateController Instance;

    public PlayerMovement playerMovement { get; private set; }
    public PlayerSwingController playerSwingController { get; private set; }
    public PlayerAnimatorController playerAnimatorController { get; private set; }

    [Header("Camera")]
    public CinemachineCamera playerCamera;
    public Transform playerSwingTarget;
    public enum PlayerState
    {
        Walking,
        Swinging,
        Cutscene,
        Spawning
    }
    public PlayerState currentPlayerState {  get; private set; }

    void Awake()
    {
        if(Instance == null) 
        {
            Instance = this;
        }

        playerAnimatorController = GetComponent<PlayerAnimatorController>();
        playerMovement = GetComponent<PlayerMovement>();
        playerSwingController = GetComponent<PlayerSwingController>();

        playerCamera.Priority = 10;

        StartMovement();
    }

    public void StartMovement()
    {
        playerMovement.enabled = true;
        playerSwingController.enabled = false;
    }

    public void StartSwing(Transform swingPivot, SwingBarController currentBar, float forwardSpeed)
    {
        currentPlayerState = PlayerState.Swinging;

        playerMovement.enabled = false;
        playerSwingController.initialForwardSpeed = forwardSpeed;
        playerSwingController.enabled = true;
        playerSwingController.SetCurrentBar(swingPivot, currentBar);
        
        DropshadowController.Instance.DisableDropshadow();
    }

    public void EndSwing()
    {
        currentPlayerState = PlayerState.Walking;

        playerMovement.enabled = true;
        playerMovement.characterController.enabled = true;
        playerSwingController.enabled = false;
        playerMovement.Launch();
        DropshadowController.Instance.ActiveDropshadow();
    }

    public void ActivatePastLayer()
    {
        playerMovement.PastCollision();
    }

    public void ActivateFutureLayer()
    {
        playerMovement.FutureCollision();
    }

    public void StartCutsceneState()
    {
        currentPlayerState = PlayerState.Cutscene;
        playerMovement.enabled = false;
    }

    public void StopCutsceneState()
    {
        currentPlayerState = PlayerState.Walking;
        playerMovement.enabled = true;
    }
}
