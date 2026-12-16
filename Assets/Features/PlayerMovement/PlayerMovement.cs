using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private float movSpeed = 5f; //Top speed for moving
    [SerializeField] private float movAccel = 20f; //How fast the player accelerates to walking speed/deaccelerates to motionless
    [SerializeField] private InputActionReference moveActionReference; //WASD or Arrow

    [Header("Dash")]
    [SerializeField] private InputActionReference dashActionReference;
    [SerializeField] private PlayerAiming playerAiming;
    [SerializeField] private float dashSpeed = 15f;
    [SerializeField] private float dashDuration = 0.12f;
    [SerializeField] private float dashCooldown = 0.65f;
    [SerializeField] private TrailRenderer dashTrail;

    private Rigidbody playerRB;
    private Transform movementCamera;
    public Vector2 MoveInput { get; private set; }
    public bool IsDashing => dashTimeRemaining > 0f;

    public Vector3 MoveDirection
    {
        get
        {
            Vector3 right = movementCamera != null
                ? Vector3.ProjectOnPlane(movementCamera.right, Vector3.up).normalized
                : Vector3.right;
            Vector3 forward = Vector3.Cross(right, Vector3.up);
            return right * MoveInput.x + forward * MoveInput.y;
        }
    }
    private Vector3 currentVelocity;
    private Vector3 dashDirection;
    private float dashTimeRemaining;
    private float nextDashTime;

    private void Awake()
    {
        playerRB = GetComponent<Rigidbody>();
        movementCamera = Camera.main?.transform;
        dashTrail.emitting = false;
    }

    void FixedUpdate()
    {
        if (dashTimeRemaining > 0f)
        {
            currentVelocity = dashDirection * dashSpeed;
            playerRB.linearVelocity = new Vector3(currentVelocity.x, playerRB.linearVelocity.y, currentVelocity.z);

            dashTimeRemaining -= Time.fixedDeltaTime;
            if (dashTimeRemaining <= 0f)
                dashTrail.emitting = false;
            return;
        }

        Vector3 desiredVelocity = Vector3.ClampMagnitude(MoveDirection, 1f) * movSpeed;

        //accelerate or deaccelerate from current velocity to desired velocity
        currentVelocity = Vector3.MoveTowards(currentVelocity, desiredVelocity, movAccel * Time.fixedDeltaTime);
        playerRB.linearVelocity = new Vector3(currentVelocity.x, playerRB.linearVelocity.y, currentVelocity.z);
    }

    void OnEnable()
    {
        moveActionReference.action.Enable();
        moveActionReference.action.performed += OnMovePerformed;
        moveActionReference.action.canceled += OnMoveCanceled;

        dashActionReference.action.Enable();
        dashActionReference.action.performed += OnDashPerformed;
    }

    void OnDisable()
    {
        moveActionReference.action.performed -= OnMovePerformed;
        moveActionReference.action.canceled -= OnMoveCanceled;
        moveActionReference.action.Disable();

        dashActionReference.action.performed -= OnDashPerformed;
        dashActionReference.action.Disable();

        dashTimeRemaining = 0f;
        dashTrail.emitting = false;
    }
    private void OnMovePerformed(InputAction.CallbackContext ctx)
    {
        MoveInput = ctx.ReadValue<Vector2>(); //get velocity vector
    }

    private void OnMoveCanceled(InputAction.CallbackContext ctx)
    {
        MoveInput = Vector2.zero; //when no movement is pressed zero the velocity
    }

    private void OnDashPerformed(InputAction.CallbackContext ctx)
    {
        if (IsDashing || Time.time < nextDashTime) return;

        Vector3 dir = MoveDirection;
        if (dir.sqrMagnitude > 0.01f)
            dashDirection = dir.normalized;
        else if (playerAiming.AimDirection.sqrMagnitude > 0.01f)
            dashDirection = playerAiming.AimDirection.normalized;
        else
            dashDirection = Vector3.forward;

        dashTimeRemaining = dashDuration;
        nextDashTime = Time.time + dashCooldown;
        dashTrail.emitting = true;
    }

}
