using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// All of the player's shooting and gun switching.
//   1 = pistol: always there, never runs out, can be fired while carrying food.
//   2 = big gun (shotgun or rifle), bought at a GunStation. Only one at a time.
//       Needs both hands: no picking up food or chopping while it's out.
//       Press 1 to put it away. When its ammo runs out it's gone.
[RequireComponent(typeof(PlayerAiming))]
public class PlayerShooting : MonoBehaviour
{
    [SerializeField] private InputActionReference attackActionReference;
    [Tooltip("Optional. Uses the default Gun Data values if empty.")]
    [SerializeField] private GunData pistol;
    [SerializeField] private float shotRadius = 0.1f; // thickness of the shot
    [SerializeField] private float tracerTime = 0.05f;

    [Header("Where the gun shows (x = right, z = forward)")]
    [SerializeField] private Vector3 pistolOffset = new Vector3(0.5f, 0f, 0.45f);
    [SerializeField] private Vector3 bigGunOffset = new Vector3(0.2f, 0f, 0.7f);

    private PlayerAiming aiming;
    private PlayerCarry carry;
    private IDamageable playerHealth;
    private InputAction pistolAction;
    private InputAction bigGunAction;

    private Transform gunPivot;
    private GameObject gunModel;
    private readonly List<LineRenderer> tracers = new List<LineRenderer>();
    private Material tracerMaterial;
    private float hideTracersTime;
    private float nextShotTime;

    public GunData BigGun { get; private set; }
    public int BigGunAmmo { get; private set; }

    // True while the two-handed gun is in the player's hands (not just put away)
    public bool BigGunOut { get; private set; }

    public GunData CurrentGun => BigGunOut ? BigGun : pistol;

    private void Awake()
    {
        aiming = GetComponent<PlayerAiming>();
        carry = GetComponent<PlayerCarry>();
        playerHealth = GetComponent<IDamageable>();
        if (pistol == null) pistol = ScriptableObject.CreateInstance<GunData>();

        // Already bound to 1 / 2 and d-pad left / right
        if (InputSystem.actions != null)
        {
            pistolAction = InputSystem.actions.FindAction("Player/Previous");
            bigGunAction = InputSystem.actions.FindAction("Player/Next");
        }
        if (pistolAction == null || bigGunAction == null) Debug.LogWarning(name + ": no gun switching input actions found.");

        gunPivot = new GameObject("GunPivot").transform;
        gunPivot.SetParent(transform, false);
        tracerMaterial = new Material(Shader.Find("Sprites/Default"));
    }

    private void Start()
    {
        ShowCurrentGun();
    }

    private void OnEnable()
    {
        if (attackActionReference != null) attackActionReference.action.Enable();
        pistolAction?.Enable();
        bigGunAction?.Enable();
    }

    private void OnDisable()
    {
        if (attackActionReference != null) attackActionReference.action.Disable();
        pistolAction?.Disable();
        bigGunAction?.Disable();
        HideTracers();
    }

    private void Update()
    {
        if (Time.time >= hideTracersTime) HideTracers();
        if (playerHealth != null && playerHealth.IsDead) return;

        if (pistolAction != null && pistolAction.WasPressedThisFrame()) SwitchToPistol();
        else if (bigGunAction != null && bigGunAction.WasPressedThisFrame()) SwitchToBigGun();

        // Hold to keep firing
        if (attackActionReference != null && attackActionReference.action.IsPressed() && Time.time >= nextShotTime)
        {
            nextShotTime = Time.time + CurrentGun.fireRate;
            Shoot();
        }
    }

    private void LateUpdate()
    {
        gunPivot.rotation = Quaternion.LookRotation(aiming.AimDirection, Vector3.up);
    }

    // ---- Switching ----

    public void SwitchToPistol()
    {
        if (!BigGunOut) return;
        BigGunOut = false;
        ShowCurrentGun();
    }

    public void SwitchToBigGun()
    {
        if (BigGunOut || BigGun == null) return;
        if (carry != null && carry.Held != null) return; // hands are full, put the food down first

        BigGunOut = true;
        ShowCurrentGun();
    }

    // Can't buy more of a gun that's already full
    public bool NeedsGun(GunData gun)
    {
        return BigGun != gun || BigGunAmmo < gun.maxAmmo;
    }

    // Replaces the current big gun, or refills it if it's the same one
    public void GiveBigGun(GunData gun)
    {
        BigGun = gun;
        BigGunAmmo = gun.maxAmmo;
        BigGunOut = carry == null || carry.Held == null;
        ShowCurrentGun();
    }

    private void ShowCurrentGun()
    {
        if (gunModel != null) Destroy(gunModel);
        gunModel = CurrentGun.CreateModel(gunPivot);
        gunModel.transform.localPosition = BigGunOut ? bigGunOffset : pistolOffset;
        UpdateHud();
    }

    private void UpdateHud()
    {
        if (UIManager.Instance == null) return;
        string text = BigGunOut ? $"{BigGun.gunName} {BigGunAmmo}" : pistol.gunName;
        UIManager.Instance.UpdateWeapon(text);
    }

    // ---- Shooting ----

    private void Shoot()
    {
        GunData gun = CurrentGun;
        HideTracers();

        for (int i = 0; i < gun.bulletsPerShot; i++)
        {
            float angle = Random.Range(-gun.spreadAngle, gun.spreadAngle);
            FireBullet(gun, Quaternion.Euler(0f, angle, 0f) * aiming.AimDirection, i);
        }
        hideTracersTime = Time.time + tracerTime;

        if (!BigGunOut) return;

        BigGunAmmo--;
        if (BigGunAmmo > 0)
        {
            UpdateHud();
            return;
        }

        // Out of ammo: the gun is gone, back to the pistol
        BigGun = null;
        BigGunOut = false;
        ShowCurrentGun();
    }

    private void FireBullet(GunData gun, Vector3 direction, int tracerIndex)
    {
        Vector3 origin = transform.position;
        Vector3 end = origin + direction * gun.range;

        // Starts inside the player's collider, so it can't hit the player
        if (Physics.SphereCast(origin, shotRadius, direction, out RaycastHit hit, gun.range,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            end = origin + direction * hit.distance;

            IDamageable victim = hit.collider.GetComponentInParent<IDamageable>();
            if (victim != null && !victim.IsDead) victim.TakeDamage(gun.damage, gameObject);
        }

        LineRenderer tracer = GetTracer(tracerIndex);
        tracer.SetPosition(0, origin + direction * 0.6f);
        tracer.SetPosition(1, end);
        tracer.enabled = true;
    }

    // One line per bullet, made the first time it's needed
    private LineRenderer GetTracer(int index)
    {
        while (tracers.Count <= index)
        {
            GameObject tracerObject = new GameObject("Tracer");
            tracerObject.transform.SetParent(transform, false);
            LineRenderer line = tracerObject.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.startWidth = line.endWidth = 0.08f;
            line.sharedMaterial = tracerMaterial;
            line.startColor = line.endColor = Color.yellow;
            line.enabled = false;
            tracers.Add(line);
        }
        return tracers[index];
    }

    private void HideTracers()
    {
        foreach (LineRenderer line in tracers)
        {
            if (line != null) line.enabled = false;
        }
    }
}
