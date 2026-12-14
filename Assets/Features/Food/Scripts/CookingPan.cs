using UnityEngine;

public class CookingPan : TableSlot
{
    [SerializeField] private AudioClip readySound;
    private Ingredient cooking;
    public float Progress => cooking != null ? cooking.CookProgress : 0f;

    public override bool CanAccept(Carryable item)
    {
        if (!IsFree) return false;

        Ingredient ingredient = item.GetComponent<Ingredient>();
        return ingredient != null && ingredient.NeedsCooking;
    }

    protected override void OnPlaced(Carryable item)
    {
        cooking = item.GetComponent<Ingredient>();
        Debug.Log(name + ": started cooking " + item.name);
    }

    protected override void OnCleared(Carryable item)
    {
        cooking = null;
    }

    private void Update()
    {
        if (cooking == null || !cooking.NeedsCooking) return;

        cooking.Cook(Time.deltaTime);
        if (!cooking.NeedsCooking) WorldAudio.Play(readySound, transform.position);
    }
}
