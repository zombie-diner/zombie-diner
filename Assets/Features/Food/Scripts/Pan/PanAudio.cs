using UnityEngine;

public class PanAudio : MonoBehaviour
{
    [SerializeField] private Pan pan;
    [SerializeField] private AudioSource sizzleAudio;
    [SerializeField] private AudioClip readySound;
    [SerializeField] private float readyVolume = 0.65f;

    private void OnEnable()
    {
        pan.Cooked += PlayReadySound;
    }

    private void OnDisable()
    {
        pan.Cooked -= PlayReadySound;
        if (sizzleAudio.isPlaying) sizzleAudio.Stop();
    }

    private void Update()
    {
        bool shouldSizzle = pan.IsSizzling;
        if (shouldSizzle && !sizzleAudio.isPlaying) sizzleAudio.Play();
        else if (!shouldSizzle && sizzleAudio.isPlaying) sizzleAudio.Stop();
    }

    private void PlayReadySound()
    {
        if (readySound != null)
            AudioSource.PlayClipAtPoint(readySound, transform.position, readyVolume);
    }
}
