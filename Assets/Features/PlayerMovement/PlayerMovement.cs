using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private float movSpeed = 5f; //Top speed for moving
    [SerializeField] private float movAccel = 20f; //How fast the player accelerates to walking speed/deaccelerates to motionless
    [SerializeField] private InputActionReference moveActionReference; //WASD or Arrow

    private Rigidbody playerRB;
    private Transform movementCamera;
    public Vector2 MoveInput { get; private set; }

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

    private void Awake()
    {
        playerRB = GetComponent<Rigidbody>();
        movementCamera = Camera.main?.transform;
    }

    void FixedUpdate()
    {
        Vector3 desiredVelocity = Vector3.ClampMagnitude(MoveDirection, 1f) * movSpeed;

        //accelerate or deaccelerate from current velocity to desired velocity
        currentVelocity = Vector3.MoveTowards(currentVelocity, desiredVelocity, movAccel * Time.fixedDeltaTime);
        playerRB.linearVelocity = new Vector3(currentVelocity.x, playerRB.linearVelocity.y, currentVelocity.z);
    }

    void OnEnable()
    {
        if(moveActionReference == null) return;
        moveActionReference.action.Enable();
        moveActionReference.action.performed += OnMovePerformed;
        moveActionReference.action.canceled += OnMoveCanceled;
    }

    void OnDisable()
    {
        if(moveActionReference == null) return;
        moveActionReference.action.performed -= OnMovePerformed;
        moveActionReference.action.canceled -= OnMoveCanceled;
        moveActionReference.action.Disable();
    }
    private void OnMovePerformed(InputAction.CallbackContext ctx)
    {
        MoveInput = ctx.ReadValue<Vector2>(); //get velocity vector
    }

    private void OnMoveCanceled(InputAction.CallbackContext ctx)
    {
        MoveInput = Vector2.zero; //when no movement is pressed zero the velocity
    }

}
