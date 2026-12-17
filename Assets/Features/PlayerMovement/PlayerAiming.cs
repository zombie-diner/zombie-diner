using UnityEngine;
using UnityEngine.InputSystem;

// ensure that the cursor ray used for the grenade circle
// runs earlier i.e. before PlayerShooting.Update()
[DefaultExecutionOrder(-10)]
[RequireComponent(typeof(PlayerMovement), typeof(Rigidbody))]
public class PlayerAiming : MonoBehaviour
{
    private Camera aimCamera;
    public bool ExternalAim { get; set; }
    internal Transform AimPivot => aimPivot;
    internal float ExternalAimDistance { get; private set; } = -1f;

    internal void SetExternalAim(Vector3 direction, float distance)
    {
        if (direction.sqrMagnitude > 0.01f) AimDirection = direction.normalized;
        ExternalAimDistance = distance;
    }
    [SerializeField] private InputActionReference aimActionReference;
    [SerializeField] private InputActionReference cursorPositionActionReference;
    [SerializeField] private InputActionReference controllerAimActionReference;
    [SerializeField] private Transform aimPivot;

    private PlayerMovement movement;
    private Rigidbody body;



    public Vector3 AimDirection { get; private set; }
    public Ray? MouseAimRay { get; private set; }
    public bool IsAiming => aimActionReference.action.IsPressed()
        || SignificantChange(controllerAimActionReference.action.ReadValue<Vector2>().sqrMagnitude);

    private void Awake()
    {
        aimCamera = Camera.main;
        movement = GetComponent<PlayerMovement>();
        body = GetComponent<Rigidbody>();
        AimDirection = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;

    }

    private void OnEnable()
    {
        if (ExternalAim) return;
        aimActionReference.action.Enable();
        cursorPositionActionReference.action.Enable();
        controllerAimActionReference.action.Enable();
    }

    private void OnDisable()
    {
        if (ExternalAim) return;
        aimActionReference.action.Disable();
        cursorPositionActionReference.action.Disable();
        controllerAimActionReference.action.Disable();
    }

    private bool SignificantChange(float f)
    {
        return f > 0.0001f;
    }

    private void Update()
    {
        if (ExternalAim) return;
        MouseAimRay = null;
        Vector2 stickInput = controllerAimActionReference.action.ReadValue<Vector2>();
        if (SignificantChange(stickInput.sqrMagnitude))
        {
            AimDirection = movement.ScreenRelativeDirection(stickInput).normalized;
            return;
        }

        // if the player is not aiming, point the aiming cone in the
        // direction of their current intended movement direction
        if (!IsAiming)
        {
            Vector3 direction = movement.MoveDirection;
            if (SignificantChange(direction.sqrMagnitude))
            {
                AimDirection = direction.normalized;
            }
            return;
        }


        // while aiming with mouse, point toward cursor
        if (aimCamera == null) return;

        Plane plane = new(Vector3.up, transform.position);
        Ray ray = aimCamera.ScreenPointToRay(cursorPositionActionReference.action.ReadValue<Vector2>());
        MouseAimRay = ray;
        if (plane.Raycast(ray, out float distance))
        {
            Vector3 direction = ray.GetPoint(distance) - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.25f) // ignore cursor within 0.5 units
            {
                AimDirection = direction.normalized;
            }
        }
    }

    private void LateUpdate()
    {
        Quaternion goal = Quaternion.LookRotation(AimDirection, Vector3.up);
        aimPivot.rotation = Quaternion.Slerp(aimPivot.rotation, goal, 1f - Mathf.Exp(-25f * Time.deltaTime));
    }
}
