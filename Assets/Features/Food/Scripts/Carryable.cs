using UnityEngine;

//put on anything a player can pickup with a Rigidbody

[RequireComponent(typeof(Rigidbody))]
public class Carryable : MonoBehaviour, IInteractable
{
    // give more priority to items on the floor
    // solves when you throw your gun on the crate because you're silly
    public int InteractPriority => CurrentSlot == null ? 15 : 10;

    public bool CanInteract(PlayerCarry player)
    {
        return player.Held == null && !IsHeld && !InContainer;
    }

    public void Interact(PlayerCarry player)
    {
        player.Grab(this);
    }
    //if dropped on floor can zombies eat it
    [SerializeField] private bool edibleOnFloor = true;

    public bool IsHeld {get; private set;}

    // True while this item sits on a plate. Items on a plate can't be picked off one by one.
    public bool InContainer { get; private set; }

    public TableSlot CurrentSlot {get; private set;}

    private Rigidbody body;
    private Collider[] colliders;
    private Edible edible;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        colliders = GetComponentsInChildren<Collider>();
        edible = GetComponent<Edible>();
    }

    //frees up table slot if zombie eats it
    private void OnDestroy()
    {
        if (CurrentSlot != null) CurrentSlot.Clear(this);
    }

    //player grabs item and it sits at hold point and stops being physical
    public void PickUp(Transform holdPoint)
    {
        LeaveSlot();
        IsHeld = true;
        InContainer = false;

        body.isKinematic = true;
        SetColliders(false);

        transform.SetParent(holdPoint);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;

        if (edible != null) edible.SetOnTable(false);
    }

    public void DropOnFloor()
    {
        LeaveSlot();
        IsHeld = false;
        InContainer = false;

        transform.SetParent(null);
        //stay upright
        transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
        SetColliders(true);
        body.isKinematic = false;
        body.linearVelocity = Vector3.zero;

        if (edible != null) edible.SetOnTable(edibleOnFloor);
    }

    public void PlaceOn(TableSlot slot)
    {
        LeaveSlot();
        IsHeld = false;
        InContainer = false;
        CurrentSlot = slot;
        slot.Place(this);


        body.isKinematic = true;
        SetColliders(true);

        transform.SetParent(slot.SnapPoint);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;
        RestOn(slot.SurfaceHeight);

        if (edible != null) edible.SetOnTable(true);
    }

    // Lift the item so its bottom sits on the given height instead of sinking into the table
    private void RestOn(float surfaceHeight)
    {
        float bottom = float.MaxValue;
        foreach (Renderer itemRenderer in GetComponentsInChildren<Renderer>())
        {
            bottom = Mathf.Min(bottom, itemRenderer.bounds.min.y);
        }

        if (bottom < float.MaxValue) transform.position += Vector3.up * (surfaceHeight - bottom);
    }
    
    // The item goes onto a plate (see Plate.Add): fixed in place and no longer individually pickable
    public void AttachTo(Transform anchor, Vector3 localPosition)
    {
        LeaveSlot();
        IsHeld = false;
        InContainer = true;

        body.isKinematic = true;
        SetColliders(false);

        transform.SetParent(anchor);
        transform.localPosition = localPosition;
        transform.localRotation = Quaternion.identity;

        // From now on zombies go after the plate, not this item by itself
        if (edible != null) edible.SetOnTable(false);
    }

    private void LeaveSlot()
    {
        if (CurrentSlot != null)
        {
            CurrentSlot.Clear(this);
            CurrentSlot = null;
        }
    }

    private void SetColliders(bool value)
    {
        foreach (Collider c in colliders)
        {
            if (c != null) c.enabled = value;
        }
    }


}
