using UnityEngine;

public static class WorldAudio
{
    public static void Play(AudioClip clip, Vector3 position, float volume = 0.65f)
    {
        if (clip == null) return;

        var sound = new GameObject(clip.name);
        sound.transform.position = position;
        AudioSource source = sound.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.clip = clip;
        source.volume = volume;
        source.spatialBlend = 1f;
        // The listener is on the overhead camera.
        source.minDistance = 10f;
        source.maxDistance = 35f;
        source.Play();
        Object.Destroy(sound, clip.length);
    }
}
