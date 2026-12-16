using UnityEngine;

// randomize audio clips from a pool without repeating the previous
// clip back-to-back cause i prefer my hurt noises being more diverse
[CreateAssetMenu(fileName = "NewSfxPool", menuName = "Audio/SFX Pool")]
public class SfxPool : ScriptableObject
{
    [SerializeField] private AudioClip[] clips;

    [System.NonSerialized] private int lastIndex = -1;

    public AudioClip Next()
    {
        if (clips == null || clips.Length == 0) return null;
        if (clips.Length == 1) return clips[0];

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
        return clips[index];
    }

    public void Play(GameManager gameManager, float volume = 1f)
    {
        AudioClip clip = Next();
        if (clip != null) gameManager.PlaySfx(clip, volume);
    }
}
