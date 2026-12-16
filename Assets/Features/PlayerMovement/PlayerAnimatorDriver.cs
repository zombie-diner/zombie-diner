using UnityEngine;

// Drives the child character's Animator (Base locomotion + UpperBody aiming/shooting/throwing)
// and two-handed weapon IK from PlayerMovement, PlayerChop, PlayerCarry, PlayerShooting, and Health.
public class PlayerAnimatorDriver : MonoBehaviour
{
    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int IsChoppingHash = Animator.StringToHash("IsChopping");
    private static readonly int IsDeadHash = Animator.StringToHash("IsDead");
    private static readonly int ShootHash = Animator.StringToHash("Shoot");
    private static readonly int ThrowHash = Animator.StringToHash("Throw");
    private static readonly int PickUpHash = Animator.StringToHash("PickUp");
    private static readonly int HitHash = Animator.StringToHash("Hit");

    [SerializeField] private Animator animator;

    private CharacterWeaponIK weaponIK;
    private Rigidbody body;
    private PlayerChop chop;
    private PlayerCarry carry;
    private PlayerShooting shooting;
    private Health health;
    private int upperBodyLayer = -1;

    private void Awake()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (animator != null)
        {
            upperBodyLayer = animator.GetLayerIndex("UpperBody");
            weaponIK = animator.GetComponent<CharacterWeaponIK>();
            if (weaponIK == null) weaponIK = animator.gameObject.AddComponent<CharacterWeaponIK>();
        }

        body = GetComponent<Rigidbody>();
        chop = GetComponent<PlayerChop>();
        carry = GetComponent<PlayerCarry>();
        shooting = GetComponent<PlayerShooting>();
        health = GetComponent<Health>();
    }

    private void OnEnable()
    {
        if (shooting != null)
        {
            shooting.OnShot += TriggerShoot;
            shooting.OnThrow += TriggerThrow;
        }
        if (carry != null) carry.OnInteractAction += TriggerPickUp;
        if (health != null) health.OnDamaged += TriggerHit;
    }

    private void OnDisable()
    {
        if (shooting != null)
        {
            shooting.OnShot -= TriggerShoot;
            shooting.OnThrow -= TriggerThrow;
        }
        if (carry != null) carry.OnInteractAction -= TriggerPickUp;
        if (health != null) health.OnDamaged -= TriggerHit;
    }

    private void Update()
    {
        if (animator == null) return;

        float speed = 0f;
        if (body != null)
        {
            Vector3 v = body.linearVelocity;
            v.y = 0f;
            speed = v.magnitude;
        }

        bool isChopping = chop != null && chop.IsChopping;
        bool isDead = health != null && health.IsDead;

        animator.SetFloat(SpeedHash, speed);
        animator.SetBool(IsChoppingHash, isChopping);
        animator.SetBool(IsDeadHash, isDead);

        if (upperBodyLayer >= 0)
        {
            float targetWeight = (isDead || isChopping) ? 0f : 1f;
            animator.SetLayerWeight(upperBodyLayer, targetWeight);
        }

        if (weaponIK != null)
        {
            Carryable held = carry != null ? carry.Held : null;
            GunPickup heldGun = held != null ? held.GetComponent<GunPickup>() : null;
            bool active = !isDead && !isChopping;
            weaponIK.StabilizeYaw = active;

            if (active && heldGun != null && (heldGun.RightGrip != null || heldGun.LeftGrip != null))
            {
                // Two-handed weapon (Shotgun / Rifle): both hands on grips
                weaponIK.RightHandTarget = heldGun.RightGrip;
                weaponIK.RightHandWeight = heldGun.RightGrip != null ? 1f : 0f;
                weaponIK.RightHandMatchRotation = true;

                weaponIK.LeftHandTarget = heldGun.LeftGrip;
                weaponIK.LeftHandWeight = heldGun.LeftGrip != null ? 1f : 0f;
                weaponIK.LeftHandMatchRotation = true;
                weaponIK.LeftHandOffset = Vector3.zero;
                weaponIK.LeftHandMaxReach = 0f;
            }
            else if (active && held != null && heldGun == null && carry.FoodHoldPoint != null)
            {
                // Hold food/tray overhead in left hand (clamped to arm reach so torso doesn't tilt)
                weaponIK.RightHandTarget = null;
                weaponIK.RightHandWeight = 0f;

                weaponIK.LeftHandTarget = carry.FoodHoldPoint;
                weaponIK.LeftHandWeight = 1f;
                weaponIK.LeftHandMatchRotation = false;
                weaponIK.LeftHandOffset = new Vector3(0f, -0.08f, 0f);
                weaponIK.LeftHandMaxReach = 0.50f;
            }
            else
            {
                weaponIK.RightHandTarget = null;
                weaponIK.RightHandWeight = 0f;
                weaponIK.LeftHandTarget = null;
                weaponIK.LeftHandWeight = 0f;
            }
        }
    }

    private void TriggerShoot()
    {
        if (animator != null) animator.SetTrigger(ShootHash);
    }

    private void TriggerThrow()
    {
        if (animator != null) animator.SetTrigger(ThrowHash);
    }

    private void TriggerPickUp()
    {
        if (animator != null) animator.SetTrigger(PickUpHash);
    }

    private void TriggerHit()
    {
        if (animator != null) animator.SetTrigger(HitHash);
    }
}
