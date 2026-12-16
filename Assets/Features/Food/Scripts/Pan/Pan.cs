using System;
using System.Collections.Generic;
using UnityEngine;

// A frying pan you can carry around, like Overcooked.
//   - Put a raw patty in it (press E holding the patty next to the pan, or holding the pan next to the patty).
//   - It only cooks while the pan sits on a stove. Take the pan off to stop cooking.
//   - Once cooked, a flashing red bar warns you: leave it on the stove too long and it burns.
//   - Hold the pan next to a plate (or hold the plate next to the pan) to move the cooked food onto the plate.
//   - Burnt food only goes in the trash.
// Stoves make one of these at the start, so there's nothing to set up.
[RequireComponent(typeof(Carryable))]
public class Pan : MonoBehaviour
{
    public static readonly List<Pan> All = new List<Pan>();

    [Tooltip("Where the food sits in the pan. Made automatically if empty.")]
    [SerializeField] private Transform contentPoint;

    private Carryable carryable;

    public event Action Cooked;

    public Ingredient Contents { get; private set; }
    public bool IsEmpty => Contents == null;
    public bool IsBeingCarried => carryable.IsHeld;
    public bool IsOnStove => carryable.CurrentSlot is CookingPan;
    public bool IsSizzling => IsOnStove && Contents != null && !Contents.IsBurnt;

    private void Awake()
    {
        carryable = GetComponent<Carryable>();
    }

    private void OnEnable()
    {
        All.Add(this);
    }

    private void OnDisable()
    {
        All.Remove(this);
    }

    // Only raw food that needs cooking, and only one thing at a time
    public bool CanAdd(Ingredient ingredient)
    {
        return IsEmpty && ingredient != null && ingredient.NeedsCooking;
    }

    public void Add(Ingredient ingredient)
    {
        if (!CanAdd(ingredient)) return;

        Contents = ingredient;
        ingredient.GetComponent<Carryable>().AttachTo(contentPoint, new Vector3(0f, ingredient.stackHeight * 0.5f, 0f));
    }

    // Hand the food over (e.g. to a plate). The caller attaches it somewhere else.
    public Ingredient TakeOut()
    {
        Ingredient food = Contents;
        Contents = null;
        return food;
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
            Contents.Cook(Time.deltaTime);
            if (!wasCooked && Contents.IsCooked)
                Cooked?.Invoke();
        }
    }
}
