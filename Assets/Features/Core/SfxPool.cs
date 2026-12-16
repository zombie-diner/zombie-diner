using UnityEngine;

// randomize audio clips from a pool without repeating the previous
// clip back-to-back cause i prefer my hurt noises being more diverse
[CreateAssetMenu(fileName = "NewSfxPool", menuName = "Audio/SFX Pool")]
public class SfxPool : ScriptableObject
{
    [SerializeField] private AudioClip[] clips;

    // make sounds be debounced by both backoff or chance
    // to away all the gooners listening to Mina and Lumine
    // making effort and hurt noises out of context
    [SerializeField, Range(0f, 1f)] private float playChance = 1f;
    [SerializeField, Min(0f)] private float minInterval = 0f;

    [System.NonSerialized] private int lastIndex = -1;
    [System.NonSerialized] private float lastPlayTime = float.NegativeInfinity;

    public AudioClip Next()
    {
        if (clips == null || clips.Length == 0) return null;

        if (minInterval > 0f)
        {
            if (Time.time < lastPlayTime) lastPlayTime = float.NegativeInfinity;
            if (Time.time < lastPlayTime + minInterval) return null;
        }

        if (playChance < 1f && Random.value > playChance) return null;

        if (clips.Length == 1)
        {
            lastPlayTime = Time.time;
            return clips[0];
        }

        int index;
        if (lastIndex < 0 || lastIndex >= clips.Length)
        {
            index = Random.Range(0, clips.Length);
        }
        else
        {
            index = Random.Range(0, clips.Length - 1);
            if (index >= lastIndex) index++;
        }

        lastIndex = index;
        lastPlayTime = Time.time;
        return clips[index];
    }

    public void Play(GameManager gameManager, float volume = 1f)
    {
        AudioClip clip = Next();
        if (clip != null) gameManager.PlaySfx(clip, volume);
    }
}
