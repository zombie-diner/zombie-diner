using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private float movSpeed = 5f; //Top speed for moving
    [SerializeField] private float movAccel = 20f; //How fast the player accelerates to walking speed/deaccelerates to motionless
    [SerializeField] private InputActionReference moveActionReference; //WASD or Arrow
    [SerializeField, Min(0.1f)] private float dashSpeed = 13f;
    [SerializeField, Min(0.02f)] private float dashDuration = 0.16f;
    [SerializeField, Min(0f)] private float dashCooldown = 0.8f;

    private Rigidbody playerRB;
    private PlayerAiming aiming;
    private InputAction dashAction;
    private Vector3 dashVelocity;
    private float dashEndsAt;
    private float nextDashTime;
    public Vector2 MoveInput { get; private set; } // public get for aiming script
    private Vector3 currentVelocity;

    private void Awake()
    {
        playerRB = GetComponent<Rigidbody>();
        aiming = GetComponent<PlayerAiming>();
        if (moveActionReference != null)
            dashAction = moveActionReference.action.actionMap.FindAction("Dash");
    }

    void FixedUpdate()
    {
        Vector3 moveInput3d = new Vector3(MoveInput.x, 0, MoveInput.y); //converting Vector2 into Vector 3
        Vector3 desiredVelocity = Vector3.ClampMagnitude(moveInput3d, 1f) * movSpeed; //The max speed normalized

        //accelerate or deaccelerate from current velocity to desired velocity
        currentVelocity = Vector3.MoveTowards(currentVelocity, desiredVelocity, movAccel * Time.fixedDeltaTime);
        Vector3 velocity = Time.time < dashEndsAt ? dashVelocity : currentVelocity;
        playerRB.linearVelocity = new Vector3(velocity.x, playerRB.linearVelocity.y, velocity.z);
    }

    void OnEnable()
    {
        if(moveActionReference == null) return;
        moveActionReference.action.Enable();
        moveActionReference.action.performed += OnMovePerformed;
        moveActionReference.action.canceled += OnMoveCanceled;
        if (dashAction != null)
        {
            dashAction.performed += OnDash;
            dashAction.Enable();
        }
    }

    void OnDisable()
    {
        if(moveActionReference == null) return;
        moveActionReference.action.performed -= OnMovePerformed;
        moveActionReference.action.canceled -= OnMoveCanceled;
        moveActionReference.action.Disable();
        if (dashAction != null)
        {
            dashAction.performed -= OnDash;
            dashAction.Disable();
        }
        MoveInput = Vector2.zero;
        dashEndsAt = 0f;
    }
    private void OnMovePerformed(InputAction.CallbackContext ctx)
    {
        MoveInput = ctx.ReadValue<Vector2>(); //get velocity vector
    }

    private void OnMoveCanceled(InputAction.CallbackContext ctx)
    {
        MoveInput = Vector2.zero; //when no movement is pressed zero the velocity
    }

    private void OnDash(InputAction.CallbackContext ctx)
    {
        if (Time.time < nextDashTime) return;

        Vector3 direction = new Vector3(MoveInput.x, 0f, MoveInput.y);
        if (direction.sqrMagnitude < 0.01f)
            direction = aiming != null ? aiming.AimDirection : transform.forward;

        dashVelocity = direction.normalized * dashSpeed;
        dashEndsAt = Time.time + dashDuration;
        nextDashTime = dashEndsAt + dashCooldown;
    }

}
