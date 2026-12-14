using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Weapons/Grenade Launcher")]
public sealed class GrenadeLauncherWeapon : Weapon
{
    [SerializeField, Min(0.1f)] private float blastRadius = 2.5f;

    public override void Fire(Vector3 origin, Vector3 direction, GameObject shooter)
    {
        Vector3 impact = GetImpactPoint(origin, direction);
        var damaged = new HashSet<IDamageable>();
        foreach (Collider collider in Physics.OverlapSphere(impact, blastRadius,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (collider.transform.IsChildOf(shooter.transform)) continue;

            IDamageable target = collider.GetComponentInParent<IDamageable>();
            if (target != null && !target.IsDead && damaged.Add(target))
                target.TakeDamage(Damage, shooter);
        }
    }

    public override void DrawAim(LineRenderer line, Vector3 origin, Vector3 direction, float groundHeight)
    {
        const int circleSegments = 32;
        Vector3 center = AtHeight(GetImpactPoint(origin, direction), groundHeight);
        line.positionCount = circleSegments + 1;
        for (int i = 0; i <= circleSegments; i++)
        {
            float angle = i * (2f * Mathf.PI / circleSegments);
            Vector3 offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * blastRadius;
            line.SetPosition(i, center + offset);
        }
    }

    private Vector3 GetImpactPoint(Vector3 origin, Vector3 direction)
    {
        float distance = Cast(origin, direction, 0f, out var hit) ? hit.distance : MaxRange;
        return origin + direction * distance;
    }
}
