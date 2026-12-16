using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Shoots the gun in the carry slot, or the pistol while carrying food.
[RequireComponent(typeof(PlayerAiming))]
public class PlayerShooting : MonoBehaviour
{
    [SerializeField] private InputActionReference attackActionReference;
    [SerializeField] private GunData pistol;
    [SerializeField] private Renderer standardAimMarker;
    [SerializeField] private LineRenderer grenadeAimMarker;
    [SerializeField] private LineRenderer tracerPrefab;
    [SerializeField] private float shotRadius = 0.1f; // thickness of the shot
    [SerializeField] private float tracerTime = 0.05f;

    [Header("Gun mount point")]
    [SerializeField] private Transform pistolMount;

    [Header("Muzzle Flash")]
    [SerializeField] private Light muzzleFlashLight;
    [SerializeField] private float flashDuration = 0.07f;
    [SerializeField] private float flashIntensity = 12f;

    [Header("Hit & Kill Audio")]
    [SerializeField, Range(0f, 1f)] private float fireVolume = 0.45f;
    [SerializeField] private AudioClip[] hitConfirmSounds;
    [SerializeField, Range(0f, 1f)] private float hitConfirmVolume = 0.16f;
    [SerializeField] private AudioClip[] killConfirmSounds;
    [SerializeField, Range(0f, 1f)] private float killConfirmVolume = 0.28f;

    public Transform PistolMount => pistolMount;

    private PlayerAiming aiming;
    private PlayerCarry carry;
    private IDamageable playerHealth;

    private GameObject pistolModel;
    private GunPickup displayedGun;
    private int displayedRounds = -1;
    private readonly List<LineRenderer> tracers = new List<LineRenderer>();
    private float hideTracersTime;
    private float flashEndTime;
    private float nextShotTime;

    private GunPickup HeldGun => carry != null && carry.Held != null
        ? carry.Held.GetComponent<GunPickup>()
        : null;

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
        standardAimMarker.enabled = true;
    }

    private void Update()
    {
        if (Time.time >= hideTracersTime) HideTracers();
        if (muzzleFlashLight.enabled)
        {
            float remaining = flashEndTime - Time.time;
            if (remaining <= 0f) muzzleFlashLight.enabled = false;
            else muzzleFlashLight.intensity = flashIntensity * (remaining / flashDuration);
        }
        if (playerHealth != null && playerHealth.IsDead) return;

        GunPickup heldGun = HeldGun;
        int rounds = heldGun != null ? heldGun.Rounds : -1;
        if (!ReferenceEquals(heldGun, displayedGun))
        {
            displayedGun = heldGun;
            pistolModel.SetActive(heldGun == null);
            UpdateHud(heldGun);
        }
        else if (rounds != displayedRounds)
        {
            UpdateHud(heldGun);
        }

        if (rounds == 0) return;

        // Hold to keep firing
        if (attackActionReference.action.IsPressed() && Time.time >= nextShotTime)
        {
            GunData gun = heldGun != null ? heldGun.Gun : pistol;
            nextShotTime = Time.time + gun.fireRate;
            Shoot(gun);
            if (heldGun != null)
            {
                heldGun.SpendRound();
                UpdateHud(heldGun);
            }
        }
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
        standardAimMarker.enabled = !showGrenadeAim;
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
        displayedRounds = gun != null ? gun.Rounds : -1;
        string text = gun == null ? pistol.gunName :
            displayedRounds == 0 ? $"{gun.Gun.gunName} | (reloading...)" : $"{gun.Gun.gunName} | {displayedRounds} / {gun.Gun.maxAmmo}";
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
        if (fireClip != null) GameManager.Instance.PlaySfx(fireClip, fireVolume);
        TriggerMuzzleFlash();
        if (gun.grenadeProjectile != null)
        {
            Vector3 origin = transform.position;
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
            if (killedAny) PlayRandomGlobal(killConfirmSounds, killConfirmVolume);
            else if (hitAny) PlayRandomGlobal(hitConfirmSounds, hitConfirmVolume);
            hideTracersTime = Time.time + tracerTime;
        }
    }

    private void PlayRandomGlobal(AudioClip[] clips, float volume)
    {
        if (clips == null || clips.Length == 0) return;
        GameManager.Instance.PlaySfx(clips[Random.Range(0, clips.Length)], volume);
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
        tracer.SetPosition(0, origin + direction * 0.6f);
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
        muzzleFlashLight.transform.position = transform.position + aiming.AimDirection * 0.7f + Vector3.up * 0.1f;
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
