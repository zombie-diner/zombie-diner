using System;
using UnityEngine;

public class Health : MonoBehaviour, IDamageable
{
    [SerializeField, Min(1f)] private float maxHealth = 100f;
    [SerializeField] private HurtVigenette hurtVignette;
    [SerializeField] private AudioClip hurtSound;
    [SerializeField] private AudioClip deathSound;

    public float Current { get; private set; }
    public float Maximum => maxHealth;
    public bool IsDead => Current <= 0f;
    public bool CanHeal => !IsDead && Current < Maximum;

    public event Action<float, float> Changed;
    public event Action Died;

    private void Awake()
    {
        Current = maxHealth;
    }

    public void TakeDamage(float amount, GameObject source)
    {
        if (IsDead || amount <= 0f) return;

        Current = Mathf.Max(0f, Current - amount);
        Changed?.Invoke(Current, Maximum);
        if (IsDead)
        {
            WorldAudio.Play(deathSound, transform.position);
            HandleDeath();
            Died?.Invoke();
        }
        else
        {
            WorldAudio.Play(hurtSound, transform.position);
            if (hurtVignette != null) hurtVignette.Flash();
        }
    }

    public void Heal(float amount)
    {
        if (!CanHeal || amount <= 0f) return;

        Current = Mathf.Min(Maximum, Current + amount);
        Changed?.Invoke(Current, Maximum);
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
