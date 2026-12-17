using UnityEngine;

public sealed class GrenadeProjectileVisuals : MonoBehaviour
{
    [SerializeField] private GrenadeProjectile projectile;
    [SerializeField] private GameObject explosionEffect;

    private void OnEnable()
    {
        projectile.Exploded += HandleExploded;
    }

    private void OnDisable()
    {
        projectile.Exploded -= HandleExploded;
    }

    private void HandleExploded(Vector3 position)
    {
        if (explosionEffect != null)
        {
            GameObject effect = Instantiate(explosionEffect, position, Quaternion.identity);
            Destroy(effect, 5f);
        }
    }
}
