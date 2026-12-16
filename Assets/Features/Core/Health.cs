using UnityEngine;

public class Health : MonoBehaviour, IDamageable
{
    [SerializeField] private GameManager gameManager;
    [SerializeField] private HurtVigenette hurtVignette;
    [SerializeField] private SfxPool lightHurtSounds;
    [SerializeField] private SfxPool heavyHurtSounds;
    [SerializeField] private float heavyHitThreshold = 20f;
    [SerializeField] private SfxPool deathSounds;
    [SerializeField] private float voiceVolume = 0.65f;

    public bool IsDead => gameManager.IsPlayerDead;
    public event System.Action OnDamaged;

    public void TakeDamage(float amount, GameObject source)
    {
        float healthBeforeHit = gameManager.PlayerHealth;
        gameManager.DamagePlayer(amount);
        if (gameManager.PlayerHealth < healthBeforeHit)
        {
            SfxPool pool = IsDead
                ? deathSounds
                : (amount >= heavyHitThreshold ? heavyHurtSounds : lightHurtSounds);
            if (pool != null) pool.Play(gameManager, voiceVolume);
            if (!IsDead) OnDamaged?.Invoke();
        }
        hurtVignette.Flash();
    }
}
