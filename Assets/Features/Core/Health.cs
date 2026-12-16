using UnityEngine;

public class Health : MonoBehaviour, IDamageable
{
    [SerializeField] private GameManager gameManager;
    [SerializeField] private HurtVigenette hurtVignette;
    [SerializeField] private AudioClip hurtSound;
    [SerializeField] private AudioClip deathSound;

    public bool IsDead => gameManager.IsPlayerDead;
    public event System.Action OnDamaged;

    public void TakeDamage(float amount, GameObject source)
    {
        float healthBeforeHit = gameManager.PlayerHealth;
        gameManager.DamagePlayer(amount);
        if (gameManager.PlayerHealth < healthBeforeHit)
        {
            AudioClip clip = IsDead ? deathSound : hurtSound;
            if (clip != null) AudioSource.PlayClipAtPoint(clip, transform.position, 0.65f);
            if (!IsDead) OnDamaged?.Invoke();
        }
        hurtVignette.Flash();
    }
}
