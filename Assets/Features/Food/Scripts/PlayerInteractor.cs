using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Unified player interaction for E (IInteractable) and hold F (IActionable).
[RequireComponent(typeof(PlayerCarry), typeof(PlayerAiming))]
public class PlayerInteractor : MonoBehaviour
{
    [SerializeField] private InputActionReference interactAction;
    [SerializeField] private InputActionReference actionInput;
    [SerializeField] private float interactRange = 2f;
    [SerializeField, Range(0f, 360f)] private float interactConeAngle = 140f;
    [SerializeField] private float aimBias = 1.2f;

    private readonly Collider[] nearbyBuffer = new Collider[64];
    private readonly List<IInteractable> interactableScratch = new List<IInteractable>();
    private readonly List<IActionable> actionableScratch = new List<IActionable>();

    private PlayerCarry carry;
    private IDamageable health;
    private PlayerAiming aiming;

    public bool ExternalInput { get; set; }
    public bool ExternalAction { get; set; }
    public bool IsPerformingAction { get; private set; }

    private void Awake()
    {
        health = GetComponent<IDamageable>();
        carry = GetComponent<PlayerCarry>();
        aiming = GetComponent<PlayerAiming>();
    }

    private void OnEnable()
    {
        if (ExternalInput) return;
        interactAction.action.Enable();
        interactAction.action.performed += OnInteract;
        actionInput.action.Enable();
        IsPerformingAction = false;
    }

    private void OnDisable()
    {
        if (ExternalInput) return;
        interactAction.action.performed -= OnInteract;
        interactAction.action.Disable();
        IsPerformingAction = false;
    }

    private void Update()
    {
        IsPerformingAction = false;
        if (health != null && health.IsDead) return;
        bool held = ExternalInput ? ExternalAction : actionInput.action.IsPressed();
        if (!held) return;

        IActionable target = FindBestActionable();
        if (target == null) return;

        target.PerformAction(carry, Time.deltaTime);
        IsPerformingAction = true;
    }

    private void OnInteract(InputAction.CallbackContext ctx) => Interact();

    internal void Interact()
    {
        if (health != null && health.IsDead) return;
        int count = Physics.OverlapSphereNonAlloc(transform.position, interactRange + 1f, nearbyBuffer);
        IInteractable target = FindBestInteractable(count);

        if (target != null)
        {
            target.Interact(carry);
            return;
        }

        // Next to a table or station that won't take it: keep holding it so it can't fall into the table.
        if (carry.Held != null && !AnySlotInRange(count))
        {
            carry.Drop();
        }
    }

    private IInteractable FindBestInteractable(int count)
    {
        IInteractable best = null;
        int bestPriority = int.MinValue;
        float bestScore = float.MaxValue;

        for (int i = 0; i < count; i++)
        {
            interactableScratch.Clear();
            nearbyBuffer[i].GetComponentsInParent(false, interactableScratch);

            for (int j = 0; j < interactableScratch.Count; j++)
            {
                IInteractable candidate = interactableScratch[j];
                if (!candidate.CanInteract(carry)) continue;
                if (!TryScoreTarget(candidate.transform.position, out float score)) continue;

                int priority = candidate.InteractPriority;
                if (priority > bestPriority || (priority == bestPriority && score < bestScore))
                {
                    bestPriority = priority;
                    bestScore = score;
                    best = candidate;
                }
            }
        }
        return best;
    }

    private IActionable FindBestActionable()
    {
        int count = Physics.OverlapSphereNonAlloc(transform.position, interactRange + 1f, nearbyBuffer);
        IActionable best = null;
        float bestScore = float.MaxValue;

        for (int i = 0; i < count; i++)
        {
            actionableScratch.Clear();
            nearbyBuffer[i].GetComponentsInParent(false, actionableScratch);

            for (int j = 0; j < actionableScratch.Count; j++)
            {
                IActionable candidate = actionableScratch[j];
                if (!candidate.CanPerformAction(carry)) continue;
                if (!TryScoreTarget(candidate.transform.position, out float score)) continue;

                if (score < bestScore)
                {
                    bestScore = score;
                    best = candidate;
                }
            }
        }
        return best;
    }

    private bool TryScoreTarget(Vector3 targetPosition, out float score)
    {
        Vector3 offset = targetPosition - transform.position;
        offset.y = 0f;
        float distance = offset.magnitude;

        if (distance > interactRange)
        {
            score = float.MaxValue;
            return false;
        }

        // Always allow picking up items right at the player's feet regardless of aim angle
        if (distance < 0.4f)
        {
            score = distance - aimBias;
            return true;
        }

        float dot = Vector3.Dot(aiming.AimDirection, offset / distance);
        float minDot = Mathf.Cos(interactConeAngle * 0.5f * Mathf.Deg2Rad);
        if (dot < minDot)
        {
            score = float.MaxValue;
            return false;
        }

        score = distance - dot * aimBias;
        return true;
    }

    private bool AnySlotInRange(int count)
    {
        for (int i = 0; i < count; i++)
        {
            TableSlot slot = nearbyBuffer[i].GetComponentInParent<TableSlot>();
            if (slot != null && TryScoreTarget(slot.SnapPoint.position, out _))
                return true;
        }
        return false;
    }
}
