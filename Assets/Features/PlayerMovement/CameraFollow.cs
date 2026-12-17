using UnityEngine;
using UnityEngine.InputSystem;

// Follows the player. Mouse: scroll to zoom, middle-drag to orbit, middle-click to reset. Gamepad: D-pad to zoom/orbit, R3 to reset.
public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;

    [Tooltip("How far the camera sits from the player along its view direction")]
    [SerializeField] private float distance = 17f;

    [Tooltip("Seconds for camera movement to catch up. 0 = instant")]
    [SerializeField] private float smoothTime = 0.15f;

    private const float MinZoomScale = 0.45f;
    private const float CloseZoomTilt = 18f;

    private Quaternion defaultRotation;
    private Vector3 followPosition;
    private Vector3 velocity;
    private float zoomDistance;
    private float targetDistance;
    private float zoomVelocity;
    private float yaw;
    private float targetYaw;
    private float yawVelocity;
    private Vector2 dragStart;
    private float dragStartYaw;
    private float pressedAt;
    private bool middlePressed;
    private bool dragged;

    internal void Follow(Transform player) => target = player;

    private void Start()
    {
        defaultRotation = transform.rotation;
        zoomDistance = targetDistance = distance;
        followPosition = target.position;
        UpdateView();
    }

    private void LateUpdate()
    {
        ReadMouse();
        ReadGamepad();
        if (smoothTime > 0f && Time.deltaTime > 0f)
        {
            followPosition = Vector3.SmoothDamp(followPosition, target.position, ref velocity, smoothTime);
            zoomDistance = Mathf.SmoothDamp(zoomDistance, targetDistance, ref zoomVelocity, smoothTime);
            yaw = Mathf.SmoothDampAngle(yaw, targetYaw, ref yawVelocity, smoothTime);
        }
        else if (smoothTime <= 0f)
        {
            followPosition = target.position;
            zoomDistance = targetDistance;
            yaw = targetYaw;
        }
        UpdateView();
    }

    private void ReadMouse()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null) return;

        float scroll = mouse.scroll.ReadValue().y;
        if (scroll != 0f)
        {
            targetDistance = Mathf.Clamp(targetDistance - Mathf.Sign(scroll) * distance * 0.1f,
                distance * MinZoomScale, distance);
        }

        Vector2 position = mouse.position.ReadValue();
        if (mouse.middleButton.wasPressedThisFrame)
        {
            dragStart = position;
            dragStartYaw = targetYaw;
            pressedAt = Time.unscaledTime;
            middlePressed = true;
            dragged = false;
        }

        if (!middlePressed) return;

        Vector2 drag = position - dragStart;
        if (drag.sqrMagnitude > 16f) dragged = true;
        if (dragged) targetYaw = dragStartYaw + drag.x * 0.25f;

        if (!mouse.middleButton.isPressed)
        {
            if (!dragged && mouse.middleButton.wasReleasedThisFrame && Time.unscaledTime - pressedAt <= 0.25f)
            {
                targetDistance = distance;
                targetYaw = 0f;
            }
            middlePressed = false;
        }
    }

    private void ReadGamepad()
    {
        if (Time.deltaTime <= 0f) return;

        Gamepad gamepad = Gamepad.current;
        if (gamepad == null) return;

        Vector2 dpad = gamepad.dpad.ReadValue();
        if (dpad.y != 0f)
        {
            targetDistance = Mathf.Clamp(targetDistance - dpad.y * distance * 0.9f * Time.deltaTime,
                distance * MinZoomScale, distance);
        }
        if (dpad.x != 0f)
        {
            targetYaw += dpad.x * 110f * Time.deltaTime;
        }

        if (gamepad.rightStickButton.wasPressedThisFrame)
        {
            targetDistance = distance;
            targetYaw = 0f;
        }
    }

    private void UpdateView()
    {
        float zoom = Mathf.InverseLerp(distance, distance * MinZoomScale, zoomDistance);
        Quaternion tilt = Quaternion.AngleAxis(-CloseZoomTilt * zoom, Vector3.right);
        Quaternion rotation = Quaternion.AngleAxis(yaw, Vector3.up) * defaultRotation * tilt;
        transform.SetPositionAndRotation(followPosition - rotation * Vector3.forward * zoomDistance, rotation);
    }
}
