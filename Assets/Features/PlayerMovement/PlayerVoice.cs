using UnityEngine;

public class PlayerVoice : MonoBehaviour
{
    [SerializeField] private PlayerVoiceSfx voiceSfx;
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private Health playerHealth;
    [SerializeField] private GameManager gameManager;

    [Header("Volumes & Thresholds")]
    [SerializeField] private float dashVolume = 0.6f;
    [SerializeField] private float voiceVolume = 0.65f;
    [SerializeField] private float heavyHitThreshold = 20f;

    public PlayerVoiceSfx VoiceSfx
    {
        get => voiceSfx;
        set => voiceSfx = value;
    }

    private void OnEnable()
    {
        playerMovement.OnDashed += HandleDashed;
        playerHealth.OnHit += HandleHit;
    }

    private void OnDisable()
    {
        playerMovement.OnDashed -= HandleDashed;
        playerHealth.OnHit -= HandleHit;
    }

    private void HandleDashed()
    {
        if (voiceSfx.Dash != null)
            voiceSfx.Dash.Play(gameManager, dashVolume);
    }

    private void HandleHit(float amount, bool isDead)
    {
        SfxPool pool = isDead
            ? voiceSfx.Death
            : (amount >= heavyHitThreshold ? voiceSfx.HeavyHurt : voiceSfx.LightHurt);

        if (pool != null)
            pool.Play(gameManager, voiceVolume);
    }
}
