using System.Collections.Generic;
using UnityEngine;

public sealed class GrenadeProjectile : MonoBehaviour
{
    [SerializeField, Min(0f)] private float arcHeight = 2f;
    [SerializeField] private ParticleSystem smoke;

    private Vector3 start;
    private Vector3 destination;
    private float travelTime;
    private float elapsed;
    private float nextSmokeTime;
    private float radius;
    private float damage;
    private GameObject owner;
    private AudioClip blastSound;

    public event System.Action<Vector3> Exploded;

    public void Launch(Vector3 impact, float duration, float blastRadius, float hitDamage, GameObject shooter, AudioClip sound)
    {
        start = transform.position;
        destination = impact;
        travelTime = duration;
        radius = blastRadius;
        damage = hitDamage;
        owner = shooter;
        blastSound = sound;

        if (smoke != null)
        {
            smoke.Play();
            smoke.Emit(2);
        }
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        float progress = Mathf.Clamp01(elapsed / travelTime);
        Vector3 arc = Vector3.up * (4f * arcHeight * progress * (1f - progress));
        transform.position = Vector3.Lerp(start, destination, progress) + arc;

        if (progress < 1f)
        {
            if (smoke != null && elapsed >= nextSmokeTime)
            {
                smoke.Emit(1);
                nextSmokeTime = elapsed + 0.03f;
            }
            return;
        }

        SoundManager.Instance.PlayAt(blastSound, destination, SoundChannel.Sfx, 0.65f);
        Exploded?.Invoke(destination);
        CoopSession.NotifyGrenadeExploded(destination);
        var damaged = new HashSet<IDamageable>();
        foreach (Collider collider in Physics.OverlapSphere(destination, radius,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (owner != null && collider.transform.IsChildOf(owner.transform)) continue;

            IDamageable target = collider.GetComponentInParent<IDamageable>();
            if (target != null && !target.IsDead && !CoopSession.IsFriendly(target) && damaged.Add(target))
                target.TakeDamage(damage, owner);
        }
        Destroy(gameObject);
    }
}
