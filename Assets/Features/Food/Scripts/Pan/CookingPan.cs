using UnityEngine;

public class CookingPan : TableSlot
{
    public override bool CanAccept(Carryable item)
    {
        return IsFree && item.GetComponent<Pan>() != null;
    }
}
