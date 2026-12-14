using UnityEngine;

[CreateAssetMenu(menuName = "Weapons/Hitscan")]
public sealed class HitscanWeapon : Weapon
{
    [SerializeField, Min(0f)] private float shotRadius = 0.1f;

    public override void Fire(Vector3 origin, Vector3 direction, GameObject shooter)
    {
        if (Cast(origin, direction, shotRadius, out var hit))
            DamageHit(hit.collider, shooter);
    }

    public override void DrawAim(LineRenderer line, Vector3 origin, Vector3 direction, float groundHeight)
    {
        float distance = Cast(origin, direction, shotRadius, out var hit) ? hit.distance : MaxRange;
        line.positionCount = 2;
        line.SetPosition(0, AtHeight(origin, groundHeight));
        line.SetPosition(1, AtHeight(origin + direction * distance, groundHeight));
    }
}
