using UnityEngine;

public class Health : MonoBehaviour, IDamageable
{
    [SerializeField] private HurtVigenette hurtVignette;

    private float currentHealth = -1f;
    private GameManager Game => GameManager.Instance;

    public bool IsLocalPlayer { get; set; } = true;
    public bool IsDead => CurrentHealth <= 0f;
    public float CurrentHealth => currentHealth >= 0f ? currentHealth : Game.PlayerHealth;
    public bool CanHeal => Game.State != GameState.GameOver && !IsDead && CurrentHealth < Game.MaxPlayerHealth;

    public event System.Action OnDamaged;
    public event System.Action<float, float> OnHealthChanged;
    public event System.Action OnDied;

    private void Start()
    {
        if (currentHealth < 0f && Game != null)
            currentHealth = Game.MaxPlayerHealth;
    }

    public void SetHealth(float value)
    {
        float max = Game != null ? Game.MaxPlayerHealth : Mathf.Max(1f, value);
        currentHealth = Mathf.Clamp(value, 0f, max);
        OnHealthChanged?.Invoke(currentHealth, max);
    }

    public void Heal(float amount)
    {
        if (!CanHeal) return;
        float max = Game.MaxPlayerHealth;
        currentHealth = Mathf.Min(max, CurrentHealth + Mathf.Max(0f, amount));
        if (IsLocalPlayer) Game.SyncLocalPlayerHealth(currentHealth);
        OnHealthChanged?.Invoke(currentHealth, max);
    }
    public event System.Action<float, bool> OnHit;

    public void TakeDamage(float amount, GameObject source)
    {
        if (IsDead || Game.State == GameState.GameOver) return;
        float healthBeforeHit = CurrentHealth;
        float max = Game.MaxPlayerHealth;
        currentHealth = Mathf.Max(0f, healthBeforeHit - Mathf.Max(0f, amount));
        if (IsLocalPlayer) Game.SyncLocalPlayerHealth(currentHealth);
        OnHealthChanged?.Invoke(currentHealth, max);

        if (currentHealth < healthBeforeHit)
        {
            bool isHeavy = amount >= 20f;
            OnHit?.Invoke(amount, IsDead);
            if (IsLocalPlayer) hurtVignette.Flash();
            if (!IsDead) OnDamaged?.Invoke();
            else OnDied?.Invoke();
            CoopSession.NotifyPlayerDamaged(this, IsDead, isHeavy);
        }
    }

    internal void PlayDamageFx(bool isDeath, bool isHeavy, bool flashVignette)
    {
        OnHit?.Invoke(isHeavy ? 20f : 1f, isDeath);
        if (flashVignette) hurtVignette.Flash();
    }
}
