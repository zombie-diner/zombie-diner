using UnityEngine;
using UnityEngine.Audio;

public enum SoundChannel
{
    Sfx,
    Enemy,
    Voice,
    Music
}

public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance { get; private set; }

    private const float MinDecibels = -80f;

    [Header("Mixer")]
    [SerializeField] private AudioMixer mixer;
    [SerializeField] private string sfxVolumeParam = "SfxVolume";
    [SerializeField] private string enemyVolumeParam = "EnemyVolume";
    [SerializeField] private string voiceVolumeParam = "VoiceVolume";
    [SerializeField] private string musicVolumeParam = "MusicVolume";

    [Header("2D Sources")]
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioSource enemySource;
    [SerializeField] private AudioSource voiceSource;
    [SerializeField] private AudioSource musicSource;

    [Header("3D Spatial Pool")]
    [SerializeField] private AudioMixerGroup sfxGroup;
    [SerializeField] private AudioMixerGroup enemyGroup;
    [SerializeField] private AudioMixerGroup voiceGroup;
    [SerializeField] private AudioSource[] spatialPool;

    private int nextSpatialIndex;

    private void Awake()
    {
        Instance = this;
    }

    private void OnEnable()
    {
        GameSettings.Changed += ApplyVolumes;
    }

    private void Start()
    {
        ApplyVolumes();
    }

    private void OnDisable()
    {
        GameSettings.Changed -= ApplyVolumes;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void Play(AudioClip clip, SoundChannel channel = SoundChannel.Sfx, float volume = 1f, bool interrupt = false)
    {
        if (clip == null) return;
        AudioSource source = GetSource(channel);
        if (interrupt) source.Stop();
        source.PlayOneShot(clip, volume);
    }

    public void Play(SfxPool pool, SoundChannel channel = SoundChannel.Sfx, float volume = 1f, bool interrupt = false)
    {
        if (pool == null) return;
        Play(pool.Next(), channel, volume, interrupt);
    }

    public void PlayAt(AudioClip clip, Vector3 position, SoundChannel channel = SoundChannel.Sfx, float volume = 1f)
    {
        if (clip == null) return;
        AudioSource source = AcquireSpatialSource();
        source.transform.position = position;
        source.outputAudioMixerGroup = GetGroup(channel);
        source.clip = clip;
        source.volume = volume;
        source.Play();
    }

    public void PlayAt(SfxPool pool, Vector3 position, SoundChannel channel = SoundChannel.Sfx, float volume = 1f)
    {
        if (pool == null) return;
        PlayAt(pool.Next(), position, channel, volume);
    }

    private void ApplyVolumes()
    {
        mixer.SetFloat(sfxVolumeParam, ToDecibels(GameSettings.SfxVolume));
        mixer.SetFloat(enemyVolumeParam, ToDecibels(GameSettings.EnemyVolume));
        mixer.SetFloat(voiceVolumeParam, ToDecibels(GameSettings.VoiceVolume));
        mixer.SetFloat(musicVolumeParam, ToDecibels(GameSettings.MusicVolume));
    }

    private static float ToDecibels(float linear)
    {
        return linear <= 0.0001f ? MinDecibels : Mathf.Log10(linear) * 20f;
    }

    private AudioSource GetSource(SoundChannel channel) => channel switch
    {
        SoundChannel.Sfx => sfxSource,
        SoundChannel.Enemy => enemySource,
        SoundChannel.Voice => voiceSource,
        SoundChannel.Music => musicSource,
        _ => throw new System.ArgumentOutOfRangeException(nameof(channel), channel, "Unsupported 2D sound channel.")
    };

    private AudioMixerGroup GetGroup(SoundChannel channel) => channel switch
    {
        SoundChannel.Sfx => sfxGroup,
        SoundChannel.Enemy => enemyGroup,
        SoundChannel.Voice => voiceGroup,
        _ => throw new System.ArgumentOutOfRangeException(nameof(channel), channel, "Unsupported 3D sound channel.")
    };

    private AudioSource AcquireSpatialSource()
    {
        for (int i = 0; i < spatialPool.Length; i++)
        {
            int index = (nextSpatialIndex + i) % spatialPool.Length;
            if (!spatialPool[index].isPlaying)
            {
                nextSpatialIndex = (index + 1) % spatialPool.Length;
                return spatialPool[index];
            }
        }

        AudioSource recycled = spatialPool[nextSpatialIndex];
        nextSpatialIndex = (nextSpatialIndex + 1) % spatialPool.Length;
        return recycled;
    }
}
