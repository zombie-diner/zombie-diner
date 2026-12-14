using UnityEngine;
using UnityEngine.InputSystem;

// Shares one carry slot across food, plates, and two-handed weapons.
//   Empty hands: grab the nearest loose item, or take a new item from the nearest crate.
//   Holding an ingredient: add it to a nearby plate that wants it next.
//   Holding a plate: scoop up a nearby ingredient that the plate wants next.
//   Otherwise: put it on the nearest slot that accepts it (table, pan, serving counter), or drop it.
public class PlayerCarry : MonoBehaviour
{
    // Interact is E or Square. Pickup shares this action map.
    [SerializeField] private InputActionReference interactAction;
    //empty child for area where food sits infront of player
    [SerializeField] private Transform holdPoint;
    //how close to interact
    [SerializeField] private float interactRange = 2f;

    private InputAction pickupAction;

    public Carryable Held {get; private set;}

    private void OnEnable()
    {
        if (interactAction == null) return;
        interactAction.action.Enable();
        interactAction.action.performed += OnInteract;
        pickupAction = interactAction.action.actionMap.FindAction("Pickup");
        if (pickupAction != null)
        {
            pickupAction.performed += OnPickup;
            pickupAction.Enable();
        }
    }

    private void OnDisable()
    {
        if (interactAction == null) return;
        interactAction.action.performed -= OnInteract;
        interactAction.action.Disable();
        if (pickupAction != null)
        {
            pickupAction.performed -= OnPickup;
            pickupAction.Disable();
        }
    }

    private void OnInteract(InputAction.CallbackContext ctx)
    {
        if (Held != null)
        {
            PutDown();
            return;
        }

        ShopOffer shop = FindNearbyShop();
        if (shop != null)
        {
            shop.TryPurchase(this);
            return;
        }

        PickUp();
    }

    private void OnPickup(InputAction.CallbackContext ctx)
    {
        if (Held != null) PutDown();
        else PickUp();
    }

    private void PickUp()
    {
        Carryable item = FindNearestItem();
        FoodCrate crate = FindNearestCrate();

        //take closer item either item on floor/table or crate of items
        bool takeItem = item != null && (crate == null || FlatDistance(transform.position, item.transform.position) <=
         FlatDistance(transform.position, crate.transform.position));
        
        if (takeItem)
        {
            Grab(item);
        }
        else if (crate != null)
        {
            Carryable fresh = crate.Spawn(holdPoint);
            if (fresh != null) Grab(fresh);
        }
    }

    internal void Grab(Carryable item)
    {
        item.PickUp(holdPoint);
        Held = item;
    }

    internal Transform HoldPoint => holdPoint;

    public ShopOffer FindNearbyShop()
    {
        ShopOffer nearest = null;
        float bestDistance = interactRange;
        foreach (ShopOffer offer in ShopOffer.All)
        {
            float distance = FlatDistance(transform.position, offer.transform.position);
            if (distance > bestDistance) continue;

            bestDistance = distance;
            nearest = offer;
        }
        return nearest;
    }

    public Component FindNearbyKitchenStation()
    {
        FoodCrate crate = Held == null ? FindNearestCrate() : null;
        Component nearest = crate;
        float bestDistance = crate != null ? FlatDistance(transform.position, crate.transform.position) : interactRange;
        foreach (TableSlot station in TableSlot.All)
        {
            float distance = FlatDistance(transform.position, station.SnapPoint.position);
            if (distance > bestDistance) continue;

            bestDistance = distance;
            nearest = station;
        }
        return nearest;
    }

    private void PutDown()
    {
        //holding ingredient, put on nearest plate that needs it
        Ingredient heldIngredient = Held.GetComponent<Ingredient>();
        if (heldIngredient != null)
        {
            Plate plate = FindNearestPlateFor(heldIngredient);
            if (plate != null)
            {
                plate.Add(heldIngredient);
                Held = null;
                return;
            }
        }

        //holding plate, grab ingredient that is accepted
        Plate heldPlate = Held.GetComponent<Plate>();
        if (heldPlate != null)
        {
            Ingredient wanted = FindNearestIngredientFor(heldPlate);
            if (wanted != null)
            {
                heldPlate.Add(wanted);
                return;
            }
        }

        //Wherever accepts it
        TableSlot slot = FindNearestAcceptingSlot();
        if (slot != null)
        {
            Held.PlaceOn(slot);
            Held = null;
            return;
        }
        // 4. Next to a table or station that won't take it: keep holding it, so it can't
        //    fall into the table or onto a plate. Step away from the tables to drop it.
        if (AnySlotInRange())
        {
            return;
        }

        // 5. Nothing around: drop it on the floor
        DropHeldItem();
    }

    public void DropHeldItem()
    {
        if (Held == null) return;
        Held.DropOnFloor();
        Held = null;
    }

    private Carryable FindNearestItem()
    {
        Carryable best = null;
        float bestDistance = interactRange;

        foreach (Carryable item in Carryable.All)
        {
            if (item.IsHeld || item.InContainer) continue;

            float distance = FlatDistance(transform.position, item.transform.position);
            if (distance <= bestDistance)
            {
                bestDistance = distance;
                best = item;
            }
        }
        return best;
    }

    private FoodCrate FindNearestCrate()
    {
        FoodCrate best = null;
        float bestDistance = interactRange;
 
        foreach (FoodCrate crate in FoodCrate.All)
        {
            float distance = FlatDistance(transform.position, crate.transform.position);
            if (distance <= bestDistance)
            {
                bestDistance = distance;
                best = crate;
            }
        }
        return best;
    }

    private Plate FindNearestPlateFor(Ingredient ingredient)
    {
        Plate best = null;
        float bestDistance = interactRange;

        foreach (Plate plate in Plate.All)
        {
            if (plate.IsBeingCarried || !plate.CanAccept(ingredient)) continue;

            float distance = FlatDistance(transform.position, plate.transform.position);
            if (distance <= bestDistance)
            {
                bestDistance = distance;
                best = plate;
            }
        }
        return best;
    }

    private Ingredient FindNearestIngredientFor(Plate plate)
    {
        Ingredient best = null;
        float bestDistance = interactRange;

        foreach (Carryable item in Carryable.All)
        {
            if (item.IsHeld || item.InContainer) continue;

            Ingredient ingredient = item.GetComponent<Ingredient>();
            if (ingredient == null || !plate.CanAccept(ingredient)) continue;

            float distance = FlatDistance(transform.position, item.transform.position);
            if (distance <= bestDistance)
            {
                bestDistance = distance;
                best = ingredient;
            }
        }
        return best;
    }

    private TableSlot FindNearestAcceptingSlot()
    {
        TableSlot best = null;
        float bestDistance = interactRange;

        foreach (TableSlot slot in TableSlot.All)
        {
            if (!slot.CanAccept(Held)) continue;

            float distance = FlatDistance(transform.position, slot.SnapPoint.position);
            if (distance <= bestDistance)
            {
                bestDistance = distance;
                best = slot;
            }
        }
        return best;
    }

    // Is any slot at all (free or not, willing or not) within reach?
    private bool AnySlotInRange()
    {
        foreach (TableSlot slot in TableSlot.All)
        {
            if (FlatDistance(transform.position, slot.SnapPoint.position) <= interactRange) return true;
        }
        return false;
    }

    //flat distance ignoring height
    private static float FlatDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f;
        b.y = 0f;
        return Vector3.Distance(a,b);
    }

}
