using UnityEngine;

public class Health : MonoBehaviour, IDamageable
{
    [SerializeField] private GameManager gameManager;
    [SerializeField] private HurtVigenette hurtVignette;

    public bool IsDead => gameManager.IsPlayerDead;

    private void OnEnable()
    {
        gameManager.PlayerDied += HandleDeath;
    }

    private void OnDisable()
    {
        gameManager.PlayerDied -= HandleDeath;
    }

    public void TakeDamage(float amount, GameObject source)
    {
        if (IsDead || amount <= 0f) return;

        gameManager.DamagePlayer(amount);
        if (!IsDead && hurtVignette != null) hurtVignette.Flash();
    }

    private void HandleDeath()
    {
        if (TryGetComponent<PlayerMovement>(out var movement)) movement.enabled = false;
        if (TryGetComponent<PlayerAiming>(out var aiming)) aiming.enabled = false;
        if (TryGetComponent<PlayerShooting>(out var shooting)) shooting.enabled = false;
        if (TryGetComponent<PlayerCarry>(out var carry))
        {
            carry.DropHeldItem();
            carry.enabled = false;
        }
        if (TryGetComponent<Rigidbody>(out var body))
        {
            body.linearVelocity = Vector3.up * body.linearVelocity.y;
        }
        if (hurtVignette != null) hurtVignette.FlashOnDeath();
    }
}
