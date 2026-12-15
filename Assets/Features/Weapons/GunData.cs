using UnityEngine;

[CreateAssetMenu(fileName = "NewGun", menuName = "Weapons/Gun Data")]
public class GunData : ScriptableObject
{
    public string gunName = "Pistol";
    public int killCost = 0;
    public float fireRate = 0.4f;
    public float bulletSpeed = 15f;
    public int damage = 1;
    public int bulletsPerShot = 1; // Set > 1 for shotguns
    public float spreadAngle = 0f; // Set > 0 for spread
    public GameObject bulletPrefab;

}
