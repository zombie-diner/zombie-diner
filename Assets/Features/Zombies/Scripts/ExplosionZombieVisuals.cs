using UnityEngine;

public class ExplosionZombieVisuals : MonoBehaviour
{
    [SerializeField] private ExplosionZombie zombie;
    [SerializeField] private Renderer[] bodyRenderers;
    [SerializeField] private GameObject explosionEffect;

    [Header("Fuse Pulse")]
    [SerializeField] private Color fusePulseColor = new Color(2.8f, 0.55f, 0.35f, 1f);
    [SerializeField] private float fusePulseSpeed = 8f;
    [SerializeField] private float fuseScaleMultiplier = 1.12f;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    private MaterialPropertyBlock propertyBlock;
    private Vector3 baseScale;

    private void Awake()
    {
        propertyBlock = new MaterialPropertyBlock();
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
        SetTint(Color.Lerp(Color.white, fusePulseColor, t));
        transform.localScale = baseScale * Mathf.Lerp(1f, fuseScaleMultiplier, t);
    }

    private void SetTint(Color color)
    {
        propertyBlock.SetColor(BaseColorId, color);
        for (int i = 0; i < bodyRenderers.Length; i++)
        {
            bodyRenderers[i].SetPropertyBlock(propertyBlock);
        }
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
