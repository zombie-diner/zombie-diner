using UnityEngine;

// The stove (kept the old CookingPan name so existing scenes still work).
// It only holds a Pan; the pan cooks whatever is in it while it sits here.
public class CookingPan : TableSlot
{
    [Tooltip("Put a pan on this stove when the game starts")]
    [SerializeField] private bool spawnPanOnStart = true;
    [SerializeField] private GameObject panPrefab;
    [SerializeField] private AudioClip readySound;

    public AudioClip ReadySound => readySound;

    public override bool CanAccept(Carryable item)
    {
        return IsFree && item.GetComponent<Pan>() != null;
    }

    private void Start()
    {
        if (!spawnPanOnStart || !IsFree) return;

        GameObject instance = Instantiate(panPrefab, SnapPoint.position, SnapPoint.rotation);
        instance.GetComponent<Carryable>().PlaceOn(this);
    }
}
