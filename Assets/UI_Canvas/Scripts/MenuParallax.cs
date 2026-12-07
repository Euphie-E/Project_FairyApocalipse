using UnityEngine;

public class MenuParallax : MonoBehaviour
{
    public float offsetMultiplier = 0.5f;
    public float smoothTime = 0.3f;

    private Vector3 startPosition;
    private Vector3 velocity;

    private void Start()
    {
        startPosition = transform.position;
    }

    private void Update()
    {
        Vector2 viewport = Camera.main.ScreenToViewportPoint(Input.mousePosition);
        Vector2 offset = viewport - new Vector2(0.5f, 0.5f);

        Vector3 target = startPosition + (Vector3)(offset * offsetMultiplier);
        transform.position = Vector3.SmoothDamp(transform.position, target, ref velocity, smoothTime);
    }
}