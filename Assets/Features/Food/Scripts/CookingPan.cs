using UnityEngine;

// The stove (kept the old CookingPan name so existing scenes still work).
// It only holds a Pan; the pan cooks whatever is in it while it sits here.
// A pan is made automatically at the start so every stove comes with one.
public class CookingPan : TableSlot
{
    [Tooltip("Put a pan on this stove when the game starts")]
    [SerializeField] private bool spawnPanOnStart = true;
    [SerializeField] private AudioClip readySound;

    public AudioClip ReadySound => readySound;

    public override bool CanAccept(Carryable item)
    {
        return IsFree && item.GetComponent<Pan>() != null;
    }

    private void Start()
    {
        if (!spawnPanOnStart || !IsFree) return;

        Pan pan = Pan.Create(SnapPoint.position);
        pan.GetComponent<Carryable>().PlaceOn(this);
    }
}
