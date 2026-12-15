using UnityEngine;

// A table slot that only takes Choppable items. Put one down (E), then hold Chop (F / gamepad X)
// next to the board with empty hands. When the bar fills, the item turns into its chopped version.
public class ChoppingBoard : TableSlot
{
    [Tooltip("Optional. Uses the StationProgressBar on this object if left empty.")]
    [SerializeField] private StationProgressBar progressBar;

    private Choppable current;
    private float progress;

    public bool HasSomethingToChop => current != null;

    private void Awake()
    {
        if (progressBar == null) progressBar = GetComponent<StationProgressBar>();
    }

    public override bool CanAccept(Carryable item)
    {
        return IsFree && item.GetComponent<Choppable>() != null;
    }

    protected override void OnPlaced(Carryable item)
    {
        current = item.GetComponent<Choppable>();
        progress = 0f;
        UpdateBar();
    }

    protected override void OnCleared(Carryable item)
    {
        current = null;
        progress = 0f;
        UpdateBar();
    }

    // Called by PlayerChop every frame the player holds Chop at this board
    public void Chop(float deltaTime)
    {
        if (current == null) return;

        progress += deltaTime;
        UpdateBar();

        if (progress >= current.ChopTime) FinishChopping();
    }

    private void FinishChopping()
    {
        Choppable whole = current;
        Clear(Item); // empties the board and resets progress

        Carryable chopped = whole.SpawnChopped(SnapPoint.position, SnapPoint.rotation);
        Destroy(whole.gameObject);

        if (chopped != null) chopped.PlaceOn(this);
    }

    private void UpdateBar()
    {
        if (progressBar == null) return;
        float total = current != null ? current.ChopTime : 1f;
        progressBar.SetProgress(current != null ? progress / total : 0f);
    }
}
