using UnityEngine;

// Drives the child character's Animator from PlayerMovement, PlayerChop, PlayerCarry, PlayerShooting, and Health.
public class PlayerAnimatorDriver : MonoBehaviour
{
    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int IsChoppingHash = Animator.StringToHash("IsChopping");
    private static readonly int IsDeadHash = Animator.StringToHash("IsDead");
    private static readonly int ShootHash = Animator.StringToHash("Shoot");
    private static readonly int PickUpHash = Animator.StringToHash("PickUp");
    private static readonly int HitHash = Animator.StringToHash("Hit");

    [SerializeField] private Animator animator;

    private Rigidbody body;
    private PlayerChop chop;
    private PlayerCarry carry;
    private PlayerShooting shooting;
    private Health health;

    private void Awake()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>();
        body = GetComponent<Rigidbody>();
        chop = GetComponent<PlayerChop>();
        carry = GetComponent<PlayerCarry>();
        shooting = GetComponent<PlayerShooting>();
        health = GetComponent<Health>();
    }

    private void OnEnable()
    {
        if (shooting != null) shooting.OnShot += TriggerShoot;
        if (carry != null) carry.OnInteractAction += TriggerPickUp;
        if (health != null) health.OnDamaged += TriggerHit;
    }

    private void OnDisable()
    {
        if (shooting != null) shooting.OnShot -= TriggerShoot;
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

        animator.SetFloat(SpeedHash, speed);
        animator.SetBool(IsChoppingHash, chop != null && chop.IsChopping);
        animator.SetBool(IsDeadHash, health != null && health.IsDead);
    }

    private void TriggerShoot()
    {
        if (animator != null) animator.SetTrigger(ShootHash);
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
