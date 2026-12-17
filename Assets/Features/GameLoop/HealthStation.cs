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
        return player.GetComponent<Health>().CanHeal;
    }

    protected override void Give(PlayerShooting player)
    {
        player.GetComponent<Health>().Heal(healAmount);
    }
}
