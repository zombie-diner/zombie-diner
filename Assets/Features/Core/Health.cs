using UnityEngine;

public class Health : MonoBehaviour, IDamageable
{
    [SerializeField] private GameManager gameManager;
    [SerializeField] private HurtVigenette hurtVignette;

    public bool IsDead => gameManager.IsPlayerDead;
    public event System.Action OnDamaged;
    public event System.Action<float, bool> OnHit;

    public void TakeDamage(float amount, GameObject source)
    {
        float healthBeforeHit = gameManager.PlayerHealth;
        gameManager.DamagePlayer(amount);
        if (gameManager.PlayerHealth < healthBeforeHit)
        {
            OnHit?.Invoke(amount, IsDead);
            if (!IsDead) OnDamaged?.Invoke();
        }
        hurtVignette.Flash();
    }
}
