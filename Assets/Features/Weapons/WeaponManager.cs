using UnityEngine;
using TMPro;

public class WeaponManager : MonoBehaviour
{
    [Header("Weapon Setup")]
    [SerializeField] private GunData defaultPistol;
    [SerializeField] private Transform firePoint; // Empty child object at the tip of the player/gun
    private GunData currentGun;
    private float nextFireTime = 0f;

    [Header("Killstreak Currency")]
    public int currentKills = 0;
    [SerializeField] private TextMeshProUGUI killstreakText; // Optional UI text

    [Header("Shop Guns (Assign in Inspector)")]
    [SerializeField] private GunData shotgunData;
    [SerializeField] private GunData rifleData;

    private void Start()
    {
        // Equip default pistol at the start of the game
        EquipGun(defaultPistol);
        UpdateUI();
    }

    private void Update()
    {
        // Left-click to shoot
        if (Input.GetMouseButton(0) && Time.time >= nextFireTime)
        {
            Shoot();
            nextFireTime = Time.time + currentGun.fireRate;
        }

        // Example hotkeys to buy guns (1 = Shotgun, 2 = Rifle)
        // You can also hook BuyGun() up to UI Buttons instead
        if (Input.GetKeyDown(KeyCode.Alpha1) && shotgunData != null)
        {
            TryBuyGun(shotgunData);
        }
        else if (Input.GetKeyDown(KeyCode.Alpha2) && rifleData != null)
        {
            TryBuyGun(rifleData);
        }
    }

    private void Shoot()
    {
        if (currentGun == null || currentGun.bulletPrefab == null || firePoint == null) return;

        for (int i = 0; i < currentGun.bulletsPerShot; i++)
        {
            // calculate spread angle if shooting multiple pellets
            float angleOffset = Random.Range(-currentGun.spreadAngle, currentGun.spreadAngle);
            Quaternion rotation = firePoint.rotation * Quaternion.Euler(0, 0, angleOffset);

            GameObject bulletObj = Instantiate(currentGun.bulletPrefab, firePoint.position, rotation);
            
            Bullet bulletScript = bulletObj.GetComponent<Bullet>();
            if (bulletScript != null)
            {
                bulletScript.damage = currentGun.damage;
            }

            Rigidbody2D rb = bulletObj.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                // Assumes firePoint.right points forward in 2D, change to firePoint.up if your sprite faces up
                rb.linearVelocity = rotation * Vector2.right * currentGun.bulletSpeed;
            }
        }
    }

    // Call this from your Enemy script right before the enemy dies
    public void AddKill()
    {
        currentKills++;
        UpdateUI();
    }

    public void TryBuyGun(GunData newGun)
    {
        // Prevent buying the gun you already hold or buying without enough kills
        if (currentGun == newGun) return;

        if (currentKills >= newGun.killCost)
        {
            currentKills -= newGun.killCost;
            EquipGun(newGun);
            UpdateUI();
        }
    }

    private void EquipGun(GunData newGun)
    {
        // Replaces the single held weapon slot
        currentGun = newGun;
        UpdateUI();
    }

    private void UpdateUI()
    {
        if (killstreakText != null)
        {
            string gunName = currentGun != null ? currentGun.gunName : "None";
            killstreakText.text = $"Kills: {currentKills} | Gun: {gunName}";
        }
    }
}
