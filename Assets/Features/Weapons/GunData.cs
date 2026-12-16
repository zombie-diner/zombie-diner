using UnityEngine;

// The stats for one gun. Make new ones with right-click > Create > Weapons > Gun Data.
// The default values are the pistol.
[CreateAssetMenu(fileName = "NewGun", menuName = "Weapons/Gun Data")]
public class GunData : ScriptableObject
{
    public string gunName = "Pistol";

    [Header("Shop (not used by the pistol)")]
    [Min(0)] public int price = 0;
    [Tooltip("Shots per magazine before the gun reloads automatically.")]
    [Min(1)] public int maxAmmo = 1;
    [Min(0.1f)] public float reloadTime = 1.5f;

    [Header("Shooting")]
    [Tooltip("Seconds between shots")]
    public float fireRate = 0.25f;
    [Tooltip("Damage of each bullet")]
    public float damage = 25f;
    public float range = 15f;
    [Tooltip("More than 1 for shotguns")]
    [Min(1)] public int bulletsPerShot = 1;
    [Tooltip("How far bullets can stray to each side, in degrees")]
    [Range(0f, 45f)] public float spreadAngle = 0f;

    [Header("Audio and optional grenade")]
    public AudioClip[] fireSounds;
    public GrenadeProjectile grenadeProjectile;
    [Min(0.1f)] public float blastRadius = 2.5f;
    [Min(1f)] public float projectileSpeed = 22f;
    public AudioClip blastSound;

    public AudioClip RandomFireSound()
    {
        if (fireSounds == null || fireSounds.Length == 0) return null;
        return fireSounds[Random.Range(0, fireSounds.Length)];
    }

    [Header("Look")]
    public GameObject modelPrefab;
    public GunPickup pickupPrefab;

    [Header("Pose (persists through Play Mode)")]
    public Vector3 heldPosition = new Vector3(0.25f, 0.1f, -0.35f);
    public Vector3 heldRotation = Vector3.zero;
    public Vector3 tablePosition = new Vector3(0f, 0.06f, 0f);
    public Vector3 tableRotation = new Vector3(0f, 35f, 90f);
}
