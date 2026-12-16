using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Shoots the gun in the carry slot, or the pistol while carrying food.
[RequireComponent(typeof(PlayerAiming))]
public class PlayerShooting : MonoBehaviour
{
    [SerializeField] private InputActionReference attackActionReference;
    [Tooltip("Optional. Uses the default Gun Data values if empty.")]
    [SerializeField] private GunData pistol;
    [SerializeField] private Renderer standardAimMarker;
    [SerializeField] private float shotRadius = 0.1f; // thickness of the shot
    [SerializeField] private float tracerTime = 0.05f;

    [Header("Where the gun shows (x = right, z = forward)")]
    [SerializeField] private Transform pistolMount;
    [SerializeField] private Vector3 pistolOffset = new Vector3(0.5f, 0f, 0.45f);

    public Transform PistolMount => pistolMount;

    private PlayerAiming aiming;
    private PlayerCarry carry;
    private IDamageable playerHealth;

    private Transform gunPivot;
    private GameObject pistolModel;
    private GunPickup displayedGun;
    private int displayedRounds = -1;
    private LineRenderer grenadeAimMarker;
    private readonly List<LineRenderer> tracers = new List<LineRenderer>();
    private Material tracerMaterial;
    private float hideTracersTime;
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
        if (pistol == null) pistol = ScriptableObject.CreateInstance<GunData>();

        gunPivot = new GameObject("GunPivot").transform;
        gunPivot.SetParent(transform, false);
        tracerMaterial = new Material(Shader.Find("Sprites/Default"));
    }

    private void Start()
    {
        if (pistolMount != null)
        {
            pistolModel = pistol.CreateModel(pistolMount);
            pistolModel.transform.localPosition = Vector3.zero;
            pistolModel.transform.localRotation = Quaternion.identity;
        }
        else
        {
            pistolModel = pistol.CreateModel(gunPivot);
            pistolModel.transform.localPosition = pistolOffset;
        }
        UpdateHud(HeldGun);
    }

    private void OnEnable()
    {
        if (attackActionReference != null) attackActionReference.action.Enable();
    }

    private void OnDisable()
    {
        if (attackActionReference != null) attackActionReference.action.Disable();
        HideTracers();
        if (grenadeAimMarker != null) grenadeAimMarker.enabled = false;
        if (standardAimMarker != null) standardAimMarker.enabled = true;
    }

    private void Update()
    {
        if (Time.time >= hideTracersTime) HideTracers();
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
        if (attackActionReference != null && attackActionReference.action.IsPressed() && Time.time >= nextShotTime)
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
        if (CanTakeGun) carry.Grab(GunPickup.Spawn(gun));
    }

    private void LateUpdate()
    {
        gunPivot.rotation = Quaternion.LookRotation(aiming.AimDirection, Vector3.up);
        if (pistolMount != null && pistolModel != null && pistol != null)
        {
            pistolModel.transform.localPosition = pistol.heldPosition;
            pistolModel.transform.localRotation = Quaternion.Euler(pistol.heldRotation);
        }
        UpdateGrenadeAim();
    }

    private void UpdateGrenadeAim()
    {
        GunData gun = CurrentGun;
        bool showGrenadeAim = gun.grenadeProjectile != null;
        if (standardAimMarker != null) standardAimMarker.enabled = !showGrenadeAim;
        if (!showGrenadeAim)
        {
            if (grenadeAimMarker != null) grenadeAimMarker.enabled = false;
            return;
        }

        const int segments = 32;
        if (grenadeAimMarker == null)
        {
            GameObject marker = new GameObject("Grenade Aim");
            marker.transform.SetParent(transform, false);
            grenadeAimMarker = marker.AddComponent<LineRenderer>();
            grenadeAimMarker.loop = true;
            grenadeAimMarker.positionCount = segments;
            grenadeAimMarker.startWidth = grenadeAimMarker.endWidth = 0.045f;
            grenadeAimMarker.sharedMaterial = tracerMaterial;
            grenadeAimMarker.startColor = grenadeAimMarker.endColor = new Color(1f, 0.6f, 0.2f);
        }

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
        if (UIManager.Instance == null) return;
        string text = gun == null ? pistol.gunName :
            displayedRounds == 0 ? $"{gun.Gun.gunName} Reloading" : $"{gun.Gun.gunName} {displayedRounds} / ∞";
        UIManager.Instance.UpdateWeapon(text);
    }

    public event System.Action OnShot;
    public event System.Action OnThrow;

    private void Shoot(GunData gun)
    {
        if (gun.grenadeProjectile != null) OnThrow?.Invoke();
        else OnShot?.Invoke();
        HideTracers();

        if (gun.fireSound != null) AudioSource.PlayClipAtPoint(gun.fireSound, transform.position, 0.65f);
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
            for (int i = 0; i < gun.bulletsPerShot; i++)
            {
                float angle = Random.Range(-gun.spreadAngle, gun.spreadAngle);
                FireBullet(gun, Quaternion.Euler(0f, angle, 0f) * aiming.AimDirection, i);
            }
            hideTracersTime = Time.time + tracerTime;
        }
    }

    private void FireBullet(GunData gun, Vector3 direction, int tracerIndex)
    {
        Vector3 origin = transform.position;
        Vector3 end = GetShotEnd(origin, direction, gun.range, out RaycastHit hit);
        if (hit.collider != null)
        {
            IDamageable victim = hit.collider.GetComponentInParent<IDamageable>();
            if (victim != null && !victim.IsDead) victim.TakeDamage(gun.damage, gameObject);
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
