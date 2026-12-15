using UnityEngine;

// Sells healing. Press E next to it with no food in your hands.
// Does nothing (and costs nothing) at full health.
public class HealthStation : ShopStation
{
    [SerializeField, Min(0)] private int price = 20;
    [SerializeField, Min(1f)] private float healAmount = 50f;

    protected override int Price => price;
    protected override string Label => $"Heal +{healAmount:0}";

    protected override bool IsNeeded(PlayerShooting player)
    {
        return GameManager.Instance != null && GameManager.Instance.CanHeal;
    }

    protected override void Give(PlayerShooting player)
    {
        GameManager.Instance.HealPlayer(healAmount);
    }

    // A green cross
    protected override GameObject CreateDisplay()
    {
        GameObject cross = new GameObject("Cross");
        cross.transform.SetParent(transform, false);
        AddBar(cross.transform, new Vector3(0.5f, 0.17f, 0.17f));
        AddBar(cross.transform, new Vector3(0.17f, 0.5f, 0.17f));
        return cross;
    }

    private static void AddBar(Transform parent, Vector3 size)
    {
        GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(bar.GetComponent<Collider>());
        bar.transform.SetParent(parent, false);
        bar.transform.localScale = size;
        bar.GetComponent<Renderer>().material.color = new Color(0.2f, 0.85f, 0.35f);
    }
}
