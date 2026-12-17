using UnityEngine;

public class ZombieVisuals : MonoBehaviour
{
    [SerializeField] private ZombieAI zombie;
    [SerializeField] private Animator animator;

    [Header("Hit Animation")]
    [SerializeField] private float hitAnimCooldown = 0.35f;

    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int AttackHash = Animator.StringToHash("Attack");
    private static readonly int HitHash = Animator.StringToHash("Hit");
    private static readonly int DeathHash = Animator.StringToHash("Death");

    private float nextHitAnimTime;

    private void OnEnable()
    {
        zombie.Attacked += HandleAttacked;
        zombie.Damaged += HandleDamaged;
        zombie.Died += HandleDied;
    }

    private void OnDisable()
    {
        zombie.Attacked -= HandleAttacked;
        zombie.Damaged -= HandleDamaged;
        zombie.Died -= HandleDied;
    }

    private void LateUpdate()
    {
        if (zombie.IsDead) return;

        animator.SetFloat(SpeedHash, zombie.CurrentSpeed);
    }

    private void HandleAttacked()
    {
        animator.SetTrigger(AttackHash);
    }

    private void HandleDamaged()
    {
        if (Time.time >= nextHitAnimTime)
        {
            animator.SetTrigger(HitHash);
            nextHitAnimTime = Time.time + hitAnimCooldown;
        }
    }

    private void HandleDied()
    {
        animator.SetFloat(SpeedHash, 0f);
        animator.SetTrigger(DeathHash);
    }
}
