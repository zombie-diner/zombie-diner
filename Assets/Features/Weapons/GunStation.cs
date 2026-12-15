using UnityEngine;

// Sells one gun. Press E next to it with no food in your hands to buy the gun,
// or to refill it if you already own it.
public class GunStation : ShopStation
{
    [SerializeField] private GunData gun;

    protected override bool IsReady => gun != null;
    protected override int Price => gun.price;
    protected override string Label => gun.gunName;

    protected override bool IsNeeded(PlayerShooting player)
    {
        return player.NeedsGun(gun);
    }

    protected override void Give(PlayerShooting player)
    {
        player.GiveBigGun(gun);
    }

    protected override GameObject CreateDisplay()
    {
        return gun.CreateModel(transform);
    }
}
