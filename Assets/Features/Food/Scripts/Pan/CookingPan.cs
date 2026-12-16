using UnityEngine;

// this is required because tableslots are all runtime only right now
// so this thing would only know its item from the start
public class CookingPan : TableSlot
{
    public override bool CanAccept(Carryable item)
    {
        return IsFree && item.GetComponent<Pan>() != null;
    }
}
