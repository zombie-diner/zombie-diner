using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Shoots the gun in the carry slot, or the pistol while carrying food.
[RequireComponent(typeof(PlayerAiming))]
public class PlayerShooting : MonoBehaviour
{
    [SerializeField] private InputActionReference attackActionReference;
    [SerializeField] private GunData pistol;
    [SerializeField] private LineRenderer grenadeAimMarker;
    [SerializeField] private LineRenderer tracerPrefab;
    [SerializeField] private float shotRadius = 0.1f; // thickness of the shot
    [SerializeField] private float tracerTime = 0.05f;

    [Header("Out of ammo")]
    [Tooltip("Seconds before the pistol can fire after a gun runs out")]
    [SerializeField, Min(0f)] private float breakDelay = 0.5f;
    [SerializeField] private SfxPool gunBreakSounds;
    [SerializeField, Range(0f, 1f)] private float gunBreakVolume = 0.6f;

    [Header("Gun mount point")]
    [SerializeField] private Transform pistolMount;
     // this controls only where the muzzle flash is
     // so that the tracer looks right. but it's not used
     // for the actual shot because we don't like point blank missing
    [SerializeField] private Transform pistolMuzzle;

    [Header("Muzzle Flash")]
    [SerializeField] private Light muzzleFlashLight;
    [SerializeField] private float flashDuration = 0.07f;
    [SerializeField] private float flashIntensity = 12f;

    [Header("Hit & Kill Audio")]
    [SerializeField, Range(0f, 1f)] private float fireVolume = 0.45f;
    [SerializeField] private SfxPool hitConfirmSounds;
    [SerializeField, Range(0f, 1f)] private float hitConfirmVolume = 0.16f;
    [SerializeField] private SfxPool killConfirmSounds;
    [SerializeField, Range(0f, 1f)] private float killConfirmVolume = 0.28f;

    public Transform PistolMount => pistolMount;

    private PlayerAiming aiming;
    private PlayerCarry carry;
    private IDamageable playerHealth;

    private GameObject pistolModel;
    private GunPickup displayedGun;
    private readonly List<LineRenderer> tracers = new List<LineRenderer>();
    private float hideTracersTime;
    private float flashEndTime;
    private float nextShotTime;

    private GunPickup HeldGun => carry != null && carry.Held != null
        ? carry.Held.GetComponent<GunPickup>()
        : null;

    private Vector3 MuzzlePosition => HeldGun != null
        ? HeldGun.MuzzlePoint.position
        : pistolMuzzle.position;

    public GunData CurrentGun
    {
        get
        {
            GunPickup gun = HeldGun;
            return gun != null ? gun.Gun : pistol;
        }
    }

    private void Awake()
    {
        aiming = GetComponent<PlayerAiming>();
        carry = GetComponent<PlayerCarry>();
        playerHealth = GetComponent<IDamageable>();
    }

    private void Start()
    {
        pistolModel = Instantiate(pistol.modelPrefab, pistolMount, false);
        pistolModel.transform.localPosition = Vector3.zero;
        pistolModel.transform.localRotation = Quaternion.identity;
        UpdateHud(HeldGun);
    }

    private void OnEnable()
    {
        attackActionReference.action.Enable();
    }

    private void OnDisable()
    {
        attackActionReference.action.Disable();
        HideTracers();
        muzzleFlashLight.enabled = false;
        grenadeAimMarker.enabled = false;
    }

    private void Update()
    {
        if (Time.time >= hideTracersTime) HideTracers();
        if (muzzleFlashLight.enabled)
        {
            float remaining = flashEndTime - Time.time;
            if (!GameSettings.FlashingLights || remaining <= 0f) muzzleFlashLight.enabled = false;
            else muzzleFlashLight.intensity = flashIntensity * (remaining / flashDuration);
        }
        if (playerHealth != null && playerHealth.IsDead) return;

        GunPickup heldGun = HeldGun;
        if (!ReferenceEquals(heldGun, displayedGun))
        {
            displayedGun = heldGun;
            pistolModel.SetActive(heldGun == null);
            UpdateHud(heldGun);
        }

        // Hold to keep firing
        if (attackActionReference.action.IsPressed() && Time.time >= nextShotTime)
        {
            GunData gun = heldGun != null ? heldGun.Gun : pistol;
            nextShotTime = Time.time + gun.fireRate;
            Shoot(gun);
            if (heldGun != null)
            {
                heldGun.SpendRound();
                if (heldGun.IsEmpty) BreakHeldGun();
                else UpdateHud(heldGun);
            }
        }
    }

    // Out of ammo: the gun is gone and the player is back to the pistol until they buy another
    private void BreakHeldGun()
    {
        carry.DestroyHeld();
        nextShotTime = Mathf.Max(nextShotTime, Time.time + breakDelay);
        SoundManager.Instance.Play(gunBreakSounds, SoundChannel.Sfx, gunBreakVolume);
    }

    public bool CanTakeGun => carry != null && carry.Held == null;

    public void GiveBigGun(GunData gun)
    {
        if (CanTakeGun) carry.Grab(Instantiate(gun.pickupPrefab).GetComponent<Carryable>());
    }

    private void LateUpdate()
    {
        pistolModel.transform.localPosition = pistol.heldPosition;
        pistolModel.transform.localRotation = Quaternion.Euler(pistol.heldRotation);
        UpdateGrenadeAim();
    }

    private void UpdateGrenadeAim()
    {
        GunData gun = CurrentGun;
        bool showGrenadeAim = gun.grenadeProjectile != null;
        if (!showGrenadeAim)
        {
            grenadeAimMarker.enabled = false;
            return;
        }

        int segments = grenadeAimMarker.positionCount;
        Vector3 center = GetGrenadeImpact(gun);
        center.y = GrenadeAimHeight;
        for (int i = 0; i < segments; i++)
        {
            float angle = i * (2f * Mathf.PI / segments);
            Vector3 offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * gun.blastRadius;
            grenadeAimMarker.SetPosition(i, center + offset);
        }
        grenadeAimMarker.enabled = true;
    }

    private void UpdateHud(GunPickup gun)
    {
        string text = gun == null ? pistol.gunName : $"{gun.Gun.gunName} | {gun.Rounds} / {gun.Gun.maxAmmo}";
        UIManager.Instance.UpdateWeapon(text);
    }

    public event System.Action OnShot;
    public event System.Action OnThrow;

    private void Shoot(GunData gun)
    {
        if (gun.grenadeProjectile != null) OnThrow?.Invoke();
        else OnShot?.Invoke();
        HideTracers();

        AudioClip fireClip = gun.RandomFireSound();
        SoundManager.Instance.Play(fireClip, SoundChannel.Sfx, fireVolume);
        TriggerMuzzleFlash();
        if (gun.grenadeProjectile != null)
        {
            Vector3 origin = MuzzlePosition;
            Vector3 impact = GetGrenadeImpact(gun);
            float duration = Mathf.Max(0.12f, Vector3.Distance(origin, impact) / gun.projectileSpeed);
            GrenadeProjectile projectile = Instantiate(gun.grenadeProjectile, origin, Quaternion.identity);
            projectile.Launch(impact, duration, gun.blastRadius, gun.damage, gameObject, gun.blastSound);
        }
        else
        {
            bool hitAny = false;
            bool killedAny = false;
            for (int i = 0; i < gun.bulletsPerShot; i++)
            {
                float angle = Random.Range(-gun.spreadAngle, gun.spreadAngle);
                FireBullet(gun, Quaternion.Euler(0f, angle, 0f) * aiming.AimDirection, i, ref hitAny, ref killedAny);
            }
            if (killedAny) SoundManager.Instance.Play(killConfirmSounds, SoundChannel.Sfx, killConfirmVolume);
            else if (hitAny) SoundManager.Instance.Play(hitConfirmSounds, SoundChannel.Sfx, hitConfirmVolume);
            hideTracersTime = Time.time + tracerTime;
        }
    }

    private void FireBullet(GunData gun, Vector3 direction, int tracerIndex, ref bool hitAny, ref bool killedAny)
    {
        Vector3 origin = transform.position;
        Vector3 end = GetShotEnd(origin, direction, gun.range, out RaycastHit hit);
        if (hit.collider != null)
        {
            IDamageable victim = hit.collider.GetComponentInParent<IDamageable>();
            if (victim != null && !victim.IsDead)
            {
                victim.TakeDamage(gun.damage, gameObject);
                hitAny = true;
                if (victim.IsDead) killedAny = true;
            }
        }

        LineRenderer tracer = GetTracer(tracerIndex);
        tracer.SetPosition(0, MuzzlePosition);
        tracer.SetPosition(1, end);
        tracer.enabled = true;
    }

    private float GrenadeAimHeight => transform.position.y - 0.49f;

    private Vector3 GetGrenadeImpact(GunData gun)
    {
        Vector3 origin = transform.position;
        Plane ground = new(Vector3.up, Vector3.up * GrenadeAimHeight);
        if (!(aiming.MouseAimRay is Ray ray) || !ground.Raycast(ray, out float hitDistance))
            return GetShotEnd(origin, aiming.AimDirection, gun.range, out _);

        Vector3 offset = ray.GetPoint(hitDistance) - origin;
        offset.y = 0f;
        float distance = offset.magnitude;
        if (distance < 0.001f) return origin;

        return GetShotEnd(origin, offset / distance, Mathf.Min(gun.range, distance), out _);
    }

    private Vector3 GetShotEnd(Vector3 origin, Vector3 direction, float range, out RaycastHit hit)
    {
        // avoid the player's own body blocking the shot
        bool blocked = Physics.SphereCast(origin, shotRadius, direction, out hit, range,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        return origin + direction * (blocked ? hit.distance : range);
    }

    // One line per bullet, made the first time it's needed
    private LineRenderer GetTracer(int index)
    {
        while (tracers.Count <= index)
        {
            LineRenderer line = Instantiate(tracerPrefab, transform);
            line.enabled = false;
            tracers.Add(line);
        }
        return tracers[index];
    }

    private void TriggerMuzzleFlash()
    {
        if (!GameSettings.FlashingLights) return;
        muzzleFlashLight.transform.position = MuzzlePosition;
        muzzleFlashLight.intensity = flashIntensity;
        muzzleFlashLight.enabled = true;
        flashEndTime = Time.time + flashDuration;
    }

    private void HideTracers()
    {
        foreach (LineRenderer line in tracers)
        {
            if (line != null) line.enabled = false;
        }
    }
}
