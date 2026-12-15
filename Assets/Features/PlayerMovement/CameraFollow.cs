using UnityEngine;

// Put on the Main Camera. Keeps the camera's angle from the scene, places it so the
// player is in the middle of the screen, and smoothly follows them around.
public class CameraFollow : MonoBehaviour
{
    [Tooltip("Leave empty to follow the object tagged Player")]
    [SerializeField] private Transform target;

    [Tooltip("How far the camera sits from the player along its view direction")]
    [SerializeField] private float distance = 17f;

    [Tooltip("Seconds to catch up. 0 = locked to the player, higher = floatier")]
    [SerializeField] private float smoothTime = 0.15f;

    private Vector3 offset;
    private Vector3 velocity;

    private void Start()
    {
        if (target == null)
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null) target = player.transform;
        }

        if (target == null)
        {
            Debug.LogWarning("CameraFollow: no target to follow.");
            enabled = false;
            return;
        }

        // Back the camera away from the player along the way it's facing, so the player is centered
        offset = -transform.forward * distance;
        transform.position = target.position + offset;
    }

    private void LateUpdate()
    {
        Vector3 goal = target.position + offset;
        transform.position = smoothTime > 0f
            ? Vector3.SmoothDamp(transform.position, goal, ref velocity, smoothTime)
            : goal;
    }
}
