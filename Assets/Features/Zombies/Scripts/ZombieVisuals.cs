using UnityEngine;

public class ZombieVisuals : MonoBehaviour
{
    [SerializeField] private ZombieAI zombie;
    [SerializeField] private Animator animator;
    [SerializeField] private Renderer[] bodyRenderers;

    [Header("Hit Flash")]
    [SerializeField] private Color hitFlashColor = new Color(2.4f, 1.4f, 1.4f, 1f);
    [SerializeField] private float hitFlashDuration = 0.1f;
    [SerializeField] private float hitAnimCooldown = 0.35f;

    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int AttackHash = Animator.StringToHash("Attack");
    private static readonly int HitHash = Animator.StringToHash("Hit");
    private static readonly int DeathHash = Animator.StringToHash("Death");
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    private MaterialPropertyBlock propertyBlock;
    private float hitFlashTimer;
    private float nextHitAnimTime;

    private void Awake()
    {
        propertyBlock = new MaterialPropertyBlock();
    }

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
        UpdateHitFlash();
    }

    public void SetTint(Color color)
    {
        propertyBlock.SetColor(BaseColorId, color);
        for (int i = 0; i < bodyRenderers.Length; i++)
        {
            bodyRenderers[i].SetPropertyBlock(propertyBlock);
        }
    }

    private void HandleAttacked()
    {
        animator.SetTrigger(AttackHash);
    }

    private void HandleDamaged()
    {
        hitFlashTimer = hitFlashDuration;
        SetTint(hitFlashColor);

        if (Time.time >= nextHitAnimTime)
        {
            animator.SetTrigger(HitHash);
            nextHitAnimTime = Time.time + hitAnimCooldown;
        }
    }

    private void HandleDied()
    {
        hitFlashTimer = 0f;
        SetTint(Color.white);
        animator.SetFloat(SpeedHash, 0f);
        animator.SetTrigger(DeathHash);
    }

    private void UpdateHitFlash()
    {
        if (hitFlashTimer <= 0f) return;

        hitFlashTimer -= Time.deltaTime;
        if (hitFlashTimer <= 0f)
        {
            SetTint(Color.white);
        }
    }
}
