using UnityEngine;
using UnityEngine.InputSystem;

// Lets the player pick things up, carry them and put them down, all with one button (E).
//   Empty hands: grab the nearest loose item, or take a new item from the nearest crate.
//   Holding an ingredient: add it to a nearby plate that wants it next.
//   Holding a plate: scoop up a nearby ingredient that the plate wants next.
//   Otherwise: put it on the nearest slot that accepts it (table, pan, serving counter), or drop it.
public class PlayerCarry : MonoBehaviour
{
    //button action normally E
    [SerializeField] private InputActionReference interactAction;
    //empty child for area where carried guns sit in front of player
    [SerializeField] private Transform holdPoint;
    //empty child on the left side where food/plates/pans sit so the right hand can shoot the pistol
    [SerializeField] private Transform foodHoldPoint;
    //how close to interact
    [SerializeField] private float interactRange = 2f;

    public Transform FoodHoldPoint => foodHoldPoint != null ? foodHoldPoint : holdPoint;
    public Carryable Held {get; private set;}
    public event System.Action OnInteractAction;

    private PlayerShooting shooting;

    private void Awake()
    {
        shooting = GetComponent<PlayerShooting>();
    }

    private void OnEnable()
    {
        interactAction.action.Enable();
        interactAction.action.performed += OnInteract;
    }

    private void OnDisable()
    {
        interactAction.action.performed -= OnInteract;
        interactAction.action.Disable();
    }

    private void OnInteract(InputAction.CallbackContext ctx)
    {
        if (Held != null)
        {
            PutDown();
        }
        else
        {
            PickUp();
        }
    }

    private void PickUp()
    {
        Carryable item = FindNearestItem();
        FoodCrate crate = FindNearestCrate();

        // Buy something if a shop station is the closest thing
        ShopStation station = FindNearestShop();
        if (station != null && shooting != null)
        {
            float distance = FlatDistance(transform.position, station.transform.position);
            if ((item == null || distance < FlatDistance(transform.position, item.transform.position)) &&
                (crate == null || distance < FlatDistance(transform.position, crate.transform.position)))
            {
                station.Buy(shooting);
                return;
            }
        }

        //take closer item either item on floor/table or crate of items
        bool takeItem = item != null && (crate == null || FlatDistance(transform.position, item.transform.position) <=
         FlatDistance(transform.position, crate.transform.position));
        
        if (takeItem)
        {
            Grab(item);
        }
        else if (crate != null)
        {
            Grab(crate.Spawn(holdPoint));
        }
    }

    internal void Grab(Carryable item)
    {
        Transform mount = FoodHoldPoint;
        GunPickup gun = item.GetComponent<GunPickup>();
        if (gun != null)
        {
            bool isGrenade = gun.Gun != null && gun.Gun.grenadeProjectile != null;
            mount = (isGrenade && shooting != null && shooting.PistolMount != null)
                ? shooting.PistolMount
                : holdPoint;
        }

        item.PickUp(mount);
        Held = item;
        OnInteractAction?.Invoke();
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

            //raw food goes into a nearby empty pan
            Cookable heldCookable = Held.GetComponent<Cookable>();
            if (heldCookable != null)
            {
                Pan pan = FindNearestPanFor(heldCookable);
                if (pan != null)
                {
                    pan.Add(heldCookable);
                    Held = null;
                    return;
                }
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

            //or take cooked food out of a nearby pan
            Pan panWithFood = FindNearestPanWithFoodFor(heldPlate);
            if (panWithFood != null)
            {
                heldPlate.Add(panWithFood.TakeOut());
                return;
            }
        }

        //holding pan: cooked food onto a nearby plate, or scoop up raw food into an empty pan
        Pan heldPan = Held.GetComponent<Pan>();
        if (heldPan != null)
        {
            if (!heldPan.IsEmpty && heldPan.Contents.IsCooked)
            {
                Plate plate = FindNearestPlateFor(heldPan.Contents.Ingredient);
                if (plate != null)
                {
                    plate.Add(heldPan.TakeOut());
                    return;
                }
            }
            else if (heldPan.IsEmpty)
            {
                Cookable raw = FindNearestCookableForPan(heldPan);
                if (raw != null)
                {
                    heldPan.Add(raw);
                    return;
                }
            }
        }

        //Wherever accepts it, unless the trash bin is closer
        TableSlot slot = FindNearestFreeSlot();
        TrashBin bin = FindNearestTrash();
        if (bin != null && (slot == null ||
            FlatDistance(transform.position, bin.transform.position) <= FlatDistance(transform.position, slot.transform.position)))
        {
            ThrowAway();
            return;
        }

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
        Held.DropOnFloor();
        Held = null;
        
    }

    private Carryable FindNearestItem()
    {
        Carryable best = null;
        float bestDistance = interactRange;

        foreach (Carryable item in Carryable.All)
        {
            // Ingredients stacked on a plate come with the plate, not one by one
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

    // Pan or plate: empty it and keep holding it. Anything else: gone.
    private void ThrowAway()
    {
        Pan pan = Held.GetComponent<Pan>();
        if (pan != null)
        {
            pan.Empty();
            return;
        }

        Plate plate = Held.GetComponent<Plate>();
        if (plate != null)
        {
            plate.Empty();
            return;
        }

        Destroy(Held.gameObject);
        Held = null;
    }

    private Pan FindNearestPanFor(Cookable cookable)
    {
        Pan best = null;
        float bestDistance = interactRange;

        foreach (Pan pan in Pan.All)
        {
            if (pan.IsBeingCarried || !pan.CanAdd(cookable)) continue;

            float distance = FlatDistance(transform.position, pan.transform.position);
            if (distance <= bestDistance)
            {
                bestDistance = distance;
                best = pan;
            }
        }
        return best;
    }

    private Pan FindNearestPanWithFoodFor(Plate plate)
    {
        Pan best = null;
        float bestDistance = interactRange;

        foreach (Pan pan in Pan.All)
        {
            if (pan.IsBeingCarried || pan.IsEmpty || !pan.Contents.IsCooked || !plate.CanAccept(pan.Contents.Ingredient)) continue;

            float distance = FlatDistance(transform.position, pan.transform.position);
            if (distance <= bestDistance)
            {
                bestDistance = distance;
                best = pan;
            }
        }
        return best;
    }

    private Cookable FindNearestCookableForPan(Pan pan)
    {
        Cookable best = null;
        float bestDistance = interactRange;

        foreach (Carryable item in Carryable.All)
        {
            if (item.IsHeld || item.InContainer) continue;

            Cookable cookable = item.GetComponent<Cookable>();
            if (cookable == null || !pan.CanAdd(cookable)) continue;

            float distance = FlatDistance(transform.position, item.transform.position);
            if (distance <= bestDistance)
            {
                bestDistance = distance;
                best = cookable;
            }
        }
        return best;
    }

    private ShopStation FindNearestShop()
    {
        ShopStation best = null;
        float bestDistance = interactRange;

        foreach (ShopStation station in ShopStation.All)
        {
            float distance = FlatDistance(transform.position, station.transform.position);
            if (distance <= bestDistance)
            {
                bestDistance = distance;
                best = station;
            }
        }
        return best;
    }

    private TrashBin FindNearestTrash()
    {
        TrashBin best = null;
        float bestDistance = interactRange;

        foreach (TrashBin bin in TrashBin.All)
        {
            float distance = FlatDistance(transform.position, bin.transform.position);
            if (distance <= bestDistance)
            {
                bestDistance = distance;
                best = bin;
            }
        }
        return best;
    }

    private TableSlot FindNearestFreeSlot()
    {
        TableSlot best = null;
        float bestDistance = interactRange;

        foreach (TableSlot slot in TableSlot.All)
        {
            // Skip slots that are taken or won't take this item (e.g. lettuce on the stove)
            if (!slot.CanAccept(Held)) continue;

            float distance = FlatDistance(transform.position, slot.transform.position);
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
