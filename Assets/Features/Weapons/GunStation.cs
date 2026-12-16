using UnityEngine;

// Sells one gun. Press E next to it with empty hands to buy and pick up the gun.
public class GunStation : ShopStation
{
    [SerializeField] private GunData gun;

    protected override int Price => gun.price;
    protected override string Label => gun.gunName;

    protected override bool IsNeeded(PlayerShooting player)
    {
        return player.CanTakeGun;
    }

    protected override void Give(PlayerShooting player)
    {
        player.GiveBigGun(gun);
    }
}
