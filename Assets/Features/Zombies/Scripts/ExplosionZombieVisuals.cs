using UnityEngine;

public class ExplosionZombieVisuals : MonoBehaviour
{
    [SerializeField] private ExplosionZombie zombie;
    [SerializeField] private ZombieVisuals visuals;
    [SerializeField] private GameObject explosionEffect;

    [Header("Fuse Pulse")]
    [SerializeField] private Color fusePulseColor = new Color(2.8f, 0.55f, 0.35f, 1f);
    [SerializeField] private float fusePulseSpeed = 8f;
    [SerializeField] private float fuseScaleMultiplier = 1.12f;

    private Vector3 baseScale;

    private void Awake()
    {
        baseScale = transform.localScale;
    }

    private void OnEnable()
    {
        zombie.Exploded += HandleExploded;
    }

    private void OnDisable()
    {
        zombie.Exploded -= HandleExploded;
    }

    private void LateUpdate()
    {
        if (zombie.IsDead || !zombie.IsFuseLit) return;

        float t = Mathf.PingPong(Time.time * fusePulseSpeed, 1f);
        visuals.SetTint(Color.Lerp(Color.white, fusePulseColor, t));
        transform.localScale = baseScale * Mathf.Lerp(1f, fuseScaleMultiplier, t);
    }

    private void HandleExploded()
    {
        if (explosionEffect != null)
        {
            GameObject effect = Instantiate(explosionEffect, transform.position, Quaternion.identity);
            Destroy(effect, 5f);
        }
    }
}
