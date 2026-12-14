using UnityEngine;

public abstract class Weapon : ScriptableObject
{
    [SerializeField, Min(0f)] private float damage = 25f;
    [SerializeField, Min(0.1f)] private float range = 15f;
    [SerializeField, Min(0.01f)] private float shotDelay = 0.25f;
    [SerializeField] private AudioClip fireSound;

    public float ShotDelay => shotDelay;
    public AudioClip FireSound => fireSound;
    protected float Damage => damage;
    protected float MaxRange => range;

    public abstract void Fire(Vector3 origin, Vector3 direction, GameObject shooter);
    public abstract void DrawAim(LineRenderer line, Vector3 origin, Vector3 direction, float groundHeight);

    protected bool Cast(Vector3 origin, Vector3 direction, float radius, out RaycastHit hit)
    {
        if (radius == 0f)
            return Physics.Raycast(origin, direction, out hit, MaxRange,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        return Physics.SphereCast(origin, radius, direction, out hit, MaxRange,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
    }

    protected void DamageHit(Collider collider, GameObject shooter)
    {
        IDamageable target = collider.GetComponentInParent<IDamageable>();
        if (target != null && !target.IsDead) target.TakeDamage(Damage, shooter);
    }

    protected static Vector3 AtHeight(Vector3 point, float height)
    {
        point.y = height;
        return point;
    }
}
