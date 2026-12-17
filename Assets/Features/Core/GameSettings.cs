using System;
using UnityEngine;

public enum PlayerVoiceId
{
    Mina = 0,
    Lumine = 1,
    Mina2 = 2
}

public enum WaveDifficulty
{
    Tame = 0,
    Oppressing = 1
}

// Saved options. Loaded before the scene so audio and the gun flash read the same values.
public static class GameSettings
{
    const string VoiceKey = "settings.voice";
    const string VoiceVolumeKey = "settings.voiceVolume";
    const string EnemyVolumeKey = "settings.enemyVolume";
    const string SfxVolumeKey = "settings.sfxVolume";
    const string MusicVolumeKey = "settings.musicVolume";
    const string FlashingLightsKey = "settings.flashingLights";
    const string DifficultyKey = "settings.difficulty";

    public static event Action Changed;

    public static PlayerVoiceId Voice { get; private set; }
    public static float VoiceVolume { get; private set; } = 1f;
    public static float EnemyVolume { get; private set; } = 1f;
    public static float SfxVolume { get; private set; } = 1f;
    public static float MusicVolume { get; private set; } = 1f;
    public static bool FlashingLights { get; private set; } = true;
    public static WaveDifficulty Difficulty { get; private set; } = WaveDifficulty.Oppressing;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Load()
    {
        PlayerVoiceId savedVoice = (PlayerVoiceId)PlayerPrefs.GetInt(VoiceKey, (int)PlayerVoiceId.Mina);
        Voice = Enum.IsDefined(typeof(PlayerVoiceId), savedVoice) ? savedVoice : PlayerVoiceId.Mina;
        VoiceVolume = PlayerPrefs.GetFloat(VoiceVolumeKey, 1f);
        EnemyVolume = PlayerPrefs.GetFloat(EnemyVolumeKey, 1f);
        SfxVolume = PlayerPrefs.GetFloat(SfxVolumeKey, 1f);
        MusicVolume = PlayerPrefs.GetFloat(MusicVolumeKey, 1f);
        FlashingLights = PlayerPrefs.GetInt(FlashingLightsKey, 1) != 0;
        WaveDifficulty savedDifficulty = (WaveDifficulty)PlayerPrefs.GetInt(DifficultyKey, (int)WaveDifficulty.Oppressing);
        Difficulty = Enum.IsDefined(typeof(WaveDifficulty), savedDifficulty) ? savedDifficulty : WaveDifficulty.Oppressing;
    }

    public static void SetVoice(PlayerVoiceId voice)
    {
        Voice = Enum.IsDefined(typeof(PlayerVoiceId), voice) ? voice : PlayerVoiceId.Mina;
        PlayerPrefs.SetInt(VoiceKey, (int)Voice);
        Changed?.Invoke();
    }

    public static void SetVoiceVolume(float value)
    {
        VoiceVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(VoiceVolumeKey, VoiceVolume);
        Changed?.Invoke();
    }

    public static void SetEnemyVolume(float value)
    {
        EnemyVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(EnemyVolumeKey, EnemyVolume);
        Changed?.Invoke();
    }

    public static void SetSfxVolume(float value)
    {
        SfxVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(SfxVolumeKey, SfxVolume);
        Changed?.Invoke();
    }

    public static void SetMusicVolume(float value)
    {
        MusicVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(MusicVolumeKey, MusicVolume);
        Changed?.Invoke();
    }

    public static void SetFlashingLights(bool enabled)
    {
        FlashingLights = enabled;
        PlayerPrefs.SetInt(FlashingLightsKey, FlashingLights ? 1 : 0);
        Changed?.Invoke();
    }

    public static void SetDifficulty(WaveDifficulty difficulty)
    {
        Difficulty = Enum.IsDefined(typeof(WaveDifficulty), difficulty) ? difficulty : WaveDifficulty.Oppressing;
        PlayerPrefs.SetInt(DifficultyKey, (int)Difficulty);
        Changed?.Invoke();
    }

    public static void Save()
    {
        PlayerPrefs.Save();
    }
}
