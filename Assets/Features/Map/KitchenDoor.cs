using UnityEngine;

// Swings open during waves and closes during intermission, driven by an AnimationCurve.
public class KitchenDoor : MonoBehaviour
{
    [SerializeField] private Transform doorHinge;
    [SerializeField] private float closedAngle = 0f;
    [SerializeField] private float openAngle = 105f;
    [SerializeField, Min(0.05f)] private float swingDuration = 0.6f;
    [SerializeField] private AnimationCurve swingCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Audio")]
    [SerializeField] private AudioClip openSound;
    [SerializeField] private AudioClip closeSound;
    [SerializeField] private float soundVolume = 0.65f;

    private float progress; // 0 = closed, 1 = open
    private float target;

    private void Start()
    {
        GameManager gm = GameManager.Instance;
        gm.OnWaveStart += Open;
        gm.OnIntermissionStart += Close;
        gm.OnGameOver += CloseNow;

        bool isWave = gm.State == GameState.Wave;
        progress = target = isWave ? 1f : 0f;
        ApplyRotation();
    }

    private void OnDestroy()
    {
        if (GameManager.Instance == null) return;
        GameManager.Instance.OnWaveStart -= Open;
        GameManager.Instance.OnIntermissionStart -= Close;
        GameManager.Instance.OnGameOver -= CloseNow;
    }

    private void Update()
    {
        if (Mathf.Approximately(progress, target)) return;

        progress = Mathf.MoveTowards(progress, target, Time.deltaTime / swingDuration);
        ApplyRotation();
    }

    private void Open(int wave)
    {
        if (target < 1f && openSound != null)
            AudioSource.PlayClipAtPoint(openSound, transform.position, soundVolume);
        target = 1f;
    }

    private void Close(int nextWave) => CloseNow();

    private void CloseNow()
    {
        if (target > 0f && closeSound != null)
            AudioSource.PlayClipAtPoint(closeSound, transform.position, soundVolume);
        target = 0f;
    }

    private void ApplyRotation()
    {
        float t = swingCurve.Evaluate(progress);
        float angle = Mathf.LerpUnclamped(closedAngle, openAngle, t);
        doorHinge.localRotation = Quaternion.Euler(0f, angle, 0f);
    }
}
