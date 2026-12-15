using UnityEngine;
using UnityEngine.InputSystem;

// Put on the player next to PlayerCarry. Hold Chop (F / gamepad X) with empty hands
// next to a chopping board that has something on it to chop.
[RequireComponent(typeof(PlayerCarry))]
public class PlayerChop : MonoBehaviour
{
    [Tooltip("Player/Chop. If left empty it uses Player/Chop from the project-wide input actions.")]
    [SerializeField] private InputActionReference chopAction;
    [SerializeField] private float chopRange = 2f;

    private PlayerCarry carry;
    private PlayerShooting shooting;
    private InputAction action;

    public bool IsChopping { get; private set; }

    private void Awake()
    {
        carry = GetComponent<PlayerCarry>();
        shooting = GetComponent<PlayerShooting>();

        if (chopAction != null) action = chopAction.action;
        else if (InputSystem.actions != null) action = InputSystem.actions.FindAction("Player/Chop");

        if (action == null) Debug.LogWarning(name + ": no Chop input action found.");
    }

    private void OnEnable()
    {
        if (action != null) action.Enable();
        IsChopping = false;
    }

    private void Update()
    {
        IsChopping = false;
        if (action == null || !action.IsPressed() || carry.Held != null) return;
        if (shooting != null && shooting.BigGunOut) return; // needs both hands

        ChoppingBoard board = FindNearestBoard();
        if (board == null) return;

        board.Chop(Time.deltaTime);
        IsChopping = true;
    }

    private ChoppingBoard FindNearestBoard()
    {
        ChoppingBoard best = null;
        float bestDistance = chopRange;

        foreach (TableSlot slot in TableSlot.All)
        {
            ChoppingBoard board = slot as ChoppingBoard;
            if (board == null || !board.HasSomethingToChop) continue;

            Vector3 offset = board.transform.position - transform.position;
            offset.y = 0f;
            float distance = offset.magnitude;
            if (distance <= bestDistance)
            {
                bestDistance = distance;
                best = board;
            }
        }
        return best;
    }
}
