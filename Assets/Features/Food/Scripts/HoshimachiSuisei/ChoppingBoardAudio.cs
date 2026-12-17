using UnityEngine;

public class ChoppingBoardAudio : MonoBehaviour
{
    [SerializeField] private ChoppingBoard board;
    [SerializeField] private SfxPool chopSounds;
    [SerializeField] private SfxPool finishSound;
    [SerializeField, Range(0f, 1f)] private float volume = 0.7f;

    private Choppable tracked;
    private float lastProgress;

    private void OnEnable()
    {
        board.Chopped += PlayFinish;
    }

    private void OnDisable()
    {
        board.Chopped -= PlayFinish;
    }

    private void Update()
    {
        Choppable food = board.CurrentChoppable;
        if (food != tracked)
        {
            tracked = food;
            lastProgress = food != null ? food.ChopProgress : 0f;
            return;
        }

        if (food == null || food.IsChopped) return;

        if (food.ChopProgress > lastProgress && chopSounds != null)
            chopSounds.Play(GameManager.Instance, volume);

        lastProgress = food.ChopProgress;
    }

    private void PlayFinish()
    {
        if (finishSound != null)
            finishSound.Play(GameManager.Instance, volume);
    }
}
