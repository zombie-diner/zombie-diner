using UnityEngine;

public class PlayerVoice : MonoBehaviour
{
    [SerializeField] private PlayerVoiceSfx voiceSfx;
    [SerializeField] private PlayerVoiceSfx lumineVoice;
    [SerializeField] private PlayerVoiceSfx mina2Voice;
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private Health playerHealth;

    [Header("Volumes & Thresholds")]
    [SerializeField] private float dashVolume = 0.6f;
    [SerializeField] private float voiceVolume = 0.65f;
    [SerializeField] private float heavyHitThreshold = 20f;

    public PlayerVoiceSfx VoiceSfx => GameSettings.Voice switch
    {
        PlayerVoiceId.Lumine => lumineVoice,
        PlayerVoiceId.Mina2 => mina2Voice,
        _ => voiceSfx
    };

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
        SoundManager.Instance.Play(VoiceSfx.Dash, SoundChannel.Voice, dashVolume);
    }

    private void HandleHit(float amount, bool isDead)
    {
        SfxPool pool = isDead
            ? VoiceSfx.Death
            : (amount >= heavyHitThreshold ? VoiceSfx.HeavyHurt : VoiceSfx.LightHurt);

        SoundManager.Instance.Play(pool, SoundChannel.Voice, voiceVolume);
    }
}
