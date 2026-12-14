using UnityEngine;

[CreateAssetMenu(menuName = "Weapons/Shotgun")]
public sealed class ShotgunWeapon : Weapon
{
    [SerializeField, Min(2)] private int pelletCount = 7;
    [SerializeField, Range(1f, 90f)] private float spreadAngle = 36f;

    public override void Fire(Vector3 origin, Vector3 direction, GameObject shooter)
    {
        int count = Mathf.Max(2, pelletCount);
        for (int i = 0; i < count; i++)
        {
            Vector3 pelletDirection = DirectionAt(direction, (float)i / (count - 1));
            if (Cast(origin, pelletDirection, 0f, out var hit))
                DamageHit(hit.collider, shooter);
        }
    }

    public override void DrawAim(LineRenderer line, Vector3 origin, Vector3 direction, float groundHeight)
    {
        const int arcSegments = 12;
        Vector3 start = AtHeight(origin, groundHeight);
        line.positionCount = arcSegments + 3;
        line.SetPosition(0, start);
        for (int i = 0; i <= arcSegments; i++)
            line.SetPosition(i + 1, start + DirectionAt(direction, (float)i / arcSegments) * MaxRange);
        line.SetPosition(arcSegments + 2, start);
    }

    private Vector3 DirectionAt(Vector3 direction, float fraction)
    {
        return Quaternion.AngleAxis((fraction - 0.5f) * spreadAngle, Vector3.up) * direction;
    }
}
