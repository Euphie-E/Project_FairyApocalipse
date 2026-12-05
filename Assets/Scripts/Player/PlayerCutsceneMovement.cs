using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerCutsceneMovement : MonoBehaviour
{
    [Header("Ground")]
    [SerializeField] private LayerMask groundLayerMask;
    [SerializeField] private float rayStartHeight = 0.5f;
    [SerializeField] private float checkDistance = 1.5f;

    public bool IsGrounded { get; private set; }

    private void LateUpdate()
    {
        CheckGround();
    }

    private void CheckGround()
    {
        Vector3 origin = transform.position + Vector3.up * rayStartHeight;
        float distance = rayStartHeight + checkDistance;

        IsGrounded = Physics.Raycast(
            origin,
            Vector3.down,
            distance,
            groundLayerMask,
            QueryTriggerInteraction.Ignore
        );
    }
}