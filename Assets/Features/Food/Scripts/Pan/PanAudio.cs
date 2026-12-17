using UnityEngine;

public class PanAudio : MonoBehaviour
{
    [SerializeField] private Pan pan;
    [SerializeField] private AudioSource sizzleAudio;
    [SerializeField] private AudioClip readySound;
    [SerializeField] private float readyVolume = 0.65f;
    [SerializeField] private SfxPool startCookSounds;
    [SerializeField] private SfxPool burntSound;
    [SerializeField, Range(0f, 1f)] private float actionVolume = 0.7f;

    private bool wasSizzling;

    private void OnEnable()
    {
        pan.Cooked += PlayReadySound;
        pan.Burnt += PlayBurnt;
    }

    private void OnDisable()
    {
        pan.Cooked -= PlayReadySound;
        pan.Burnt -= PlayBurnt;
        if (sizzleAudio.isPlaying) sizzleAudio.Stop();
        wasSizzling = false;
    }

    private void Update()
    {
        bool shouldSizzle = pan.IsSizzling;
        if (shouldSizzle && !sizzleAudio.isPlaying) sizzleAudio.Play();
        else if (!shouldSizzle && sizzleAudio.isPlaying) sizzleAudio.Stop();

        if (shouldSizzle && !wasSizzling && startCookSounds != null)
            startCookSounds.Play(GameManager.Instance, actionVolume);
        wasSizzling = shouldSizzle;
    }

    private void PlayReadySound()
    {
        if (readySound != null)
            AudioSource.PlayClipAtPoint(readySound, transform.position, readyVolume);
    }

    private void PlayBurnt()
    {
        if (burntSound != null)
            burntSound.Play(GameManager.Instance, actionVolume);
    }
}
