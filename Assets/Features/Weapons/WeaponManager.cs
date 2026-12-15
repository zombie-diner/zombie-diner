using UnityEngine;
using TMPro;

public class WeaponManager : MonoBehaviour
{
    [Header("Weapon Setup")]
    [SerializeField] private GunData defaultPistol;
    [SerializeField] private Transform firePoint; // Empty 3D child object at gun muzzle
    private GunData currentGun;
    private float nextFireTime = 0f;

    [Header("Killstreak Currency")]
    public int currentKills = 0;
    [SerializeField] private TextMeshProUGUI killstreakText;

    [Header("Shop Guns (Assign in Inspector)")]
    [SerializeField] private GunData shotgunData;
    [SerializeField] private GunData rifleData;

    private void Start()
    {
        EquipGun(defaultPistol);
        UpdateUI();
    }

    private void Update()
    {
        if (currentGun == null) return;

        if (Input.GetMouseButton(0) && Time.time >= nextFireTime)
        {
            Shoot();
            nextFireTime = Time.time + currentGun.fireRate;
        }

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
        if (currentGun.bulletPrefab == null || firePoint == null) return;

        for (int i = 0; i < currentGun.bulletsPerShot; i++)
        {
            float yawSpread = Random.Range(-currentGun.spreadAngle, currentGun.spreadAngle);
            float pitchSpread = Random.Range(-currentGun.spreadAngle * 0.5f, currentGun.spreadAngle * 0.5f);
            Quaternion rotation = firePoint.rotation * Quaternion.Euler(pitchSpread, yawSpread, 0f);

            GameObject bulletObj = Instantiate(currentGun.bulletPrefab, firePoint.position, rotation);

            Bullet bulletScript = bulletObj.GetComponent<Bullet>();
            if (bulletScript != null)
            {
                bulletScript.damage = currentGun.damage;
            }

            Rigidbody rb = bulletObj.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.linearVelocity = rotation * Vector3.forward * currentGun.bulletSpeed;
            }
        }
    }

    public void AddKill()
    {
        currentKills++;
        UpdateUI();
    }

    public void TryBuyGun(GunData newGun)
    {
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
