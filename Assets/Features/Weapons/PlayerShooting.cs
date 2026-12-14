using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

[RequireComponent(typeof(PlayerAiming))]
public class PlayerShooting : MonoBehaviour
{
    [SerializeField] private InputActionReference attackActionReference;
    [SerializeField] private Weapon pistol;

    [Header("Aim Indicator")]
    [SerializeField] private Material indicatorMaterial;
    [SerializeField, Min(0.01f)] private float indicatorWidth = 0.06f;
    [SerializeField] private float indicatorHeightOffset = -0.95f;
    [SerializeField] private Color readyColor = new Color(0.35f, 1f, 0.55f, 0.85f);
    [SerializeField] private Color cooldownColor = new Color(1f, 0.6f, 0.15f, 0.85f);

    private PlayerAiming aiming;
    private PlayerCarry carry;
    private IDamageable playerHealth;
    private Weapon activeWeapon;
    private AudioSource shotAudio;
    private LineRenderer indicator;
    private Material indicatorInstance;
    private float nextShotTime;

    private void Awake()
    {
        aiming = GetComponent<PlayerAiming>();
        carry = GetComponent<PlayerCarry>();
        playerHealth = GetComponent<IDamageable>();
        shotAudio = gameObject.AddComponent<AudioSource>();
        shotAudio.playOnAwake = false;

        var indicatorObject = new GameObject("Weapon Aim");
        indicatorObject.transform.SetParent(transform, false);
        indicator = indicatorObject.AddComponent<LineRenderer>();
        indicator.useWorldSpace = true;
        indicator.alignment = LineAlignment.View;
        indicator.widthMultiplier = indicatorWidth;
        indicator.shadowCastingMode = ShadowCastingMode.Off;
        indicator.receiveShadows = false;
        indicator.enabled = false;
        if (indicatorMaterial != null)
        {
            indicatorInstance = new Material(indicatorMaterial);
            indicator.sharedMaterial = indicatorInstance;
        }
    }

    private void OnEnable()
    {
        if (attackActionReference != null) attackActionReference.action.Enable();
    }

    private void OnDisable()
    {
        if (attackActionReference != null) attackActionReference.action.Disable();
        indicator.enabled = false;
    }

    private void OnDestroy()
    {
        if (indicatorInstance != null) Destroy(indicatorInstance);
    }

    private void LateUpdate()
    {
        if (playerHealth != null && playerHealth.IsDead) return;

        Weapon equipped = GetEquippedWeapon();
        if (equipped == null) return;
        if (equipped != activeWeapon)
        {
            activeWeapon = equipped;
            if (UIManager.Instance != null) UIManager.Instance.UpdateWeapon(equipped.name);
        }

        Vector3 origin = transform.position;
        Vector3 direction = aiming.AimDirection;
        if (Time.time >= nextShotTime && attackActionReference != null && attackActionReference.action.IsPressed())
        {
            nextShotTime = Time.time + equipped.ShotDelay;
            if (equipped.FireSound != null) shotAudio.PlayOneShot(equipped.FireSound, 0.65f);
            equipped.Fire(origin, direction, gameObject);
        }

        if (!isActiveAndEnabled || indicatorInstance == null) return;
        indicatorInstance.color = Time.time >= nextShotTime ? readyColor : cooldownColor;
        equipped.DrawAim(indicator, origin, direction, origin.y + indicatorHeightOffset);
        indicator.enabled = true;
    }

    private Weapon GetEquippedWeapon()
    {
        if (carry != null && carry.Held != null &&
            carry.Held.TryGetComponent<WeaponPickup>(out var pickup) && pickup.Weapon != null)
        {
            return pickup.Weapon;
        }
        return pistol;
    }
}
