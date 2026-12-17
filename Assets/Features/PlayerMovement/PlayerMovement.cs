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
    [SerializeField] private SfxPool dashSounds;
    [SerializeField, Range(0f, 1f)] private float dashVolume = 0.7f;

    [Header("Footsteps")]
    [SerializeField] private SfxPool leftStepSounds;
    [SerializeField] private SfxPool rightStepSounds;
    [SerializeField] private float stepDistance = 1.6f;
    [SerializeField, Range(0f, 1f)] private float stepVolume = 0.25f;

    private Rigidbody playerRB;
    private IDamageable health;
    private Transform movementCamera;
    public Vector2 MoveInput { get; private set; }
    public bool IsDashing => dashTimeRemaining > 0f;
    public event System.Action OnDashed;

    public Vector3 MoveDirection => ScreenRelativeDirection(MoveInput);

    public Vector3 ScreenRelativeDirection(Vector2 input)
    {
        Vector3 right = Vector3.ProjectOnPlane(movementCamera.right, Vector3.up).normalized;
        Vector3 forward = Vector3.Cross(right, Vector3.up);
        return right * input.x + forward * input.y;
    }
    private Vector3 currentVelocity;
    private Vector3 dashDirection;
    private float dashTimeRemaining;
    private float nextDashTime;
    private Vector3 lastStepPosition;
    private float stepDistanceAccum;
    private bool nextStepLeft = true;

    private void Awake()
    {
        health = GetComponent<IDamageable>();
        playerRB = GetComponent<Rigidbody>();
        movementCamera = Camera.main.transform;
        dashTrail.emitting = false;
        lastStepPosition = transform.position;
    }

    void FixedUpdate()
    {
        if (health != null && health.IsDead)
        {
            playerRB.linearVelocity = Vector3.zero;
            currentVelocity = Vector3.zero;
            dashTimeRemaining = 0f;
            dashTrail.emitting = false;
            return;
        }

        if (dashTimeRemaining > 0f)
        {
            currentVelocity = dashDirection * dashSpeed;
            playerRB.linearVelocity = new Vector3(currentVelocity.x, playerRB.linearVelocity.y, currentVelocity.z);
            lastStepPosition = transform.position;

            dashTimeRemaining -= Time.fixedDeltaTime;
            if (dashTimeRemaining <= 0f)
                dashTrail.emitting = false;
            return;
        }

        Vector3 desiredVelocity = Vector3.ClampMagnitude(MoveDirection, 1f) * movSpeed;

        //accelerate or deaccelerate from current velocity to desired velocity
        currentVelocity = Vector3.MoveTowards(currentVelocity, desiredVelocity, movAccel * Time.fixedDeltaTime);
        playerRB.linearVelocity = new Vector3(currentVelocity.x, playerRB.linearVelocity.y, currentVelocity.z);

        UpdateFootsteps();
    }

    private void UpdateFootsteps()
    {
        Vector3 pos = transform.position;
        Vector3 delta = pos - lastStepPosition;
        delta.y = 0f;
        lastStepPosition = pos;

        float moved = delta.magnitude;
        if (moved > 0.005f)
        {
            stepDistanceAccum += moved;
            if (stepDistanceAccum >= stepDistance)
            {
                stepDistanceAccum -= stepDistance;
                SfxPool pool = nextStepLeft ? leftStepSounds : rightStepSounds;
                SoundManager.Instance.Play(pool, SoundChannel.Sfx, stepVolume);
                nextStepLeft = !nextStepLeft;
            }
        }
        else
        {
            stepDistanceAccum = stepDistance * 0.6f;
        }
    }

    void OnEnable()
    {
        lastStepPosition = transform.position;
        moveActionReference.action.Enable();
        moveActionReference.action.performed += OnMovePerformed;
        moveActionReference.action.canceled += OnMoveCanceled;

        dashActionReference.action.Enable();
        dashActionReference.action.performed += OnDashPerformed;
    }

    void OnDisable()
    {
        MoveInput = Vector2.zero;
        currentVelocity = Vector3.zero;
        if (playerRB != null && !playerRB.isKinematic) playerRB.linearVelocity = Vector3.zero;
        moveActionReference.action.performed -= OnMovePerformed;
        moveActionReference.action.canceled -= OnMoveCanceled;
        moveActionReference.action.Disable();

        dashActionReference.action.performed -= OnDashPerformed;
        dashActionReference.action.Disable();

        // Keys released while paused never send "canceled", so forget the old input here
        MoveInput = Vector2.zero;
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
        TryDash();
    }

    internal void TryDash()
    {
        if ((health != null && health.IsDead) || IsDashing || Time.time < nextDashTime) return;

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

        SoundManager.Instance.Play(dashSounds, SoundChannel.Sfx, dashVolume);
        OnDashed?.Invoke();
    }

}
