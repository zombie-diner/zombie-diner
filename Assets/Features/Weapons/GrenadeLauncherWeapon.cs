using UnityEngine;

[CreateAssetMenu(menuName = "Weapons/Grenade Launcher")]
public sealed class GrenadeLauncherWeapon : Weapon
{
    [SerializeField, Min(0.1f)] private float blastRadius = 2.5f;
    [SerializeField] private AudioClip blastSound;
    [SerializeField] private GrenadeProjectile projectilePrefab;
    [SerializeField, Min(1f)] private float projectileSpeed = 22f;

    public override void Fire(Vector3 origin, Vector3 direction, GameObject shooter)
    {
        Vector3 impact = GetImpactPoint(origin, direction);
        float duration = Mathf.Max(0.12f, Vector3.Distance(origin, impact) / projectileSpeed);
        GrenadeProjectile projectile = Instantiate(projectilePrefab, origin, Quaternion.identity);
        projectile.Launch(impact, duration, blastRadius, Damage, shooter, blastSound);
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
