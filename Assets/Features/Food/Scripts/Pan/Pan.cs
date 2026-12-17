using System;
using UnityEngine;

// A frying pan you can carry around, like Overcooked.
//   - Put a raw patty in it (press E holding the patty next to the pan, or holding the pan next to the patty).
//   - It only cooks while the pan sits on a stove. Take the pan off to stop cooking.
//   - Once cooked, a flashing red bar warns you: leave it on the stove too long and it burns.
//   - Hold the pan next to a plate (or hold the plate next to the pan) to move the cooked food onto the plate.
//   - Burnt food only goes in the trash.
// Stoves make one of these at the start, so there's nothing to set up.
[RequireComponent(typeof(Carryable))]
public class Pan : MonoBehaviour, IInteractable
{
    public int InteractPriority => 20;

    public bool CanInteract(PlayerCarry player)
    {
        if (IsBeingCarried || player.Held == null) return false;

        Cookable heldCookable = player.Held.GetComponent<Cookable>();
        if (heldCookable != null) return CanAdd(heldCookable);

        Plate heldPlate = player.Held.GetComponent<Plate>();
        return heldPlate != null && !IsEmpty && Contents.IsCooked && heldPlate.CanAccept(Contents.Ingredient);
    }

    public void Interact(PlayerCarry player)
    {
        Cookable heldCookable = player.Held.GetComponent<Cookable>();
        if (heldCookable != null)
        {
            player.Release();
            Add(heldCookable);
            return;
        }

        Plate heldPlate = player.Held.GetComponent<Plate>();
        if (heldPlate != null) heldPlate.Add(TakeOut());
    }
    [Tooltip("Point where food sits in the pan.")]
    [SerializeField] private Transform contentPoint;

    private Carryable carryable;

    public event Action Cooked;
    public event Action Burnt;

    public Cookable Contents { get; private set; }
    public bool IsEmpty => Contents == null;
    public bool IsBeingCarried => carryable.IsHeld;
    public bool IsOnStove => carryable.CurrentSlot is CookingPan;
    public bool IsSizzling => IsOnStove && Contents != null && !Contents.IsBurnt;

    private void Awake()
    {
        carryable = GetComponent<Carryable>();
    }

    // Only raw food that needs cooking, and only one thing at a time
    public bool CanAdd(Cookable cookable)
    {
        return IsEmpty && cookable != null && cookable.NeedsCooking;
    }

    public void Add(Cookable cookable)
    {
        if (!CanAdd(cookable)) return;

        Contents = cookable;
        cookable.GetComponent<Carryable>().AttachTo(contentPoint, new Vector3(0f, cookable.Ingredient.stackHeight * 0.5f, 0f));
    }

    // Hand the food over (e.g. to a plate). The caller attaches it somewhere else.
    public Ingredient TakeOut()
    {
        Cookable food = Contents;
        Contents = null;
        return food.Ingredient;
    }

    // Throw away whatever is in the pan (trash bin)
    public void Empty()
    {
        if (Contents != null) Destroy(Contents.gameObject);
        Contents = null;
    }

    private void Update()
    {
        // Food was destroyed or moved somewhere else
        if (Contents != null && Contents.transform.parent != contentPoint) Contents = null;

        if (Contents == null)
        {
            return;
        }

        if (IsOnStove)
        {
            bool wasCooked = Contents.IsCooked;
            bool wasBurnt = Contents.IsBurnt;
            Contents.Cook(Time.deltaTime);
            if (!wasCooked && Contents.IsCooked)
                Cooked?.Invoke();
            if (!wasBurnt && Contents.IsBurnt)
                Burnt?.Invoke();
        }
    }
}
