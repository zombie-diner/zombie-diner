using System;
using UnityEngine;

// A table slot that accepts any item, and lets the player chop it if it has a Choppable component.
// Put a Choppable down (E), then hold Chop (F / gamepad X) next to the board with empty hands.
public class ChoppingBoard : TableSlot, IActionable
{
    public event Action Chopped;

    public Choppable CurrentChoppable { get; private set; }
    public bool HasSomethingToChop => CurrentChoppable != null;

    public bool CanPerformAction(PlayerCarry player) => player.Held == null && HasSomethingToChop;

    public void PerformAction(PlayerCarry player, float deltaTime) => Chop(deltaTime);

    protected override void OnPlaced(Carryable item)
    {
        CurrentChoppable = item.GetComponent<Choppable>();
    }

    protected override void OnCleared(Carryable item)
    {
        CurrentChoppable = null;
    }

    // Called by PlayerChop every frame the player holds Chop at this board
    public void Chop(float deltaTime)
    {
        if (CurrentChoppable == null) return;

        CurrentChoppable.Chop(deltaTime);

        if (CurrentChoppable.IsChopped) FinishChopping();
    }

    private void FinishChopping()
    {
        Choppable whole = CurrentChoppable;
        Clear(Item);

        Carryable chopped = whole.SpawnChopped(SnapPoint.position, SnapPoint.rotation);
        Destroy(whole.gameObject);

        chopped.PlaceOn(this);
        Chopped?.Invoke();
    }
}
