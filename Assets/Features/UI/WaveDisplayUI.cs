using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Displays the intermission hourglass countdown and active wave tally marks.
public class WaveDisplayUI : MonoBehaviour
{
    [Header("Hourglass (Intermission)")]
    [SerializeField] private Image hourglassImage;
    [SerializeField] private TextMeshProUGUI countdownText;
    [SerializeField] private Sprite[] hourglassFrames;
    [SerializeField] private int drainFrameCount = 21;
    [SerializeField] private float flipDuration = 0.42f;

    [Header("Tally Marks (Active Wave)")]
    [SerializeField] private RectTransform tallyRoot;
    [SerializeField] private Image tallyGroupA;
    [SerializeField] private Image tallyGroupB;
    [SerializeField] private TextMeshProUGUI waveNumberText;
    [SerializeField] private Sprite[] tallySprites;
    [SerializeField] private float popDuration = 0.28f;
    [SerializeField] private AnimationCurve popCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    private float flipTimer = -1f;
    private float popTimer = -1f;
    private int lastSeconds = -1;

    private void Start()
    {
        GameManager gm = GameManager.Instance;
        gm.OnWaveStart += OnWaveStart;
        gm.OnIntermissionStart += OnIntermissionStart;

        if (gm.State == GameState.Wave) ShowTallies(gm.CurrentWave);
        else OnIntermissionStart(gm.CurrentWave + 1);
    }

    private void OnDestroy()
    {
        if (GameManager.Instance == null) return;
        GameManager.Instance.OnWaveStart -= OnWaveStart;
        GameManager.Instance.OnIntermissionStart -= OnIntermissionStart;
    }

    private void Update()
    {
        GameManager gm = GameManager.Instance;

        if (gm.State == GameState.Intermission)
        {
            int frame = Mathf.Clamp(Mathf.FloorToInt(gm.IntermissionProgress * (drainFrameCount - 1)), 0, drainFrameCount - 1);
            hourglassImage.sprite = hourglassFrames[frame];

            int sec = Mathf.CeilToInt(gm.IntermissionRemaining);
            if (sec != lastSeconds) countdownText.text = (lastSeconds = sec).ToString();
        }
        else if (flipTimer >= 0f)
        {
            flipTimer += Time.deltaTime;
            int flipCount = hourglassFrames.Length - drainFrameCount;
            if (flipTimer >= flipDuration || flipCount <= 0)
            {
                flipTimer = -1f;
                hourglassImage.enabled = false;
                ShowTallies(gm.CurrentWave);
            }
            else
            {
                int offset = Mathf.Clamp(Mathf.FloorToInt((flipTimer / flipDuration) * flipCount), 0, flipCount - 1);
                hourglassImage.sprite = hourglassFrames[drainFrameCount + offset];
            }
        }

        if (popTimer >= 0f)
        {
            popTimer += Time.deltaTime;
            float t = Mathf.Clamp01(popTimer / popDuration);
            tallyRoot.localScale = Vector3.one * Mathf.LerpUnclamped(1.38f, 1f, popCurve.Evaluate(t));
            if (t >= 1f) popTimer = -1f;
        }
    }

    private void OnIntermissionStart(int nextWave)
    {
        flipTimer = -1f;
        lastSeconds = -1;
        tallyRoot.gameObject.SetActive(false);
        hourglassImage.enabled = true;
        hourglassImage.sprite = hourglassFrames[0];
        countdownText.enabled = true;
    }

    private void OnWaveStart(int wave)
    {
        countdownText.enabled = false;
        tallyRoot.gameObject.SetActive(false);
        hourglassImage.enabled = true;
        flipTimer = 0f;
    }

    private void ShowTallies(int wave)
    {
        hourglassImage.enabled = false;
        countdownText.enabled = false;
        tallyRoot.gameObject.SetActive(wave > 0);

        bool useTallies = wave >= 1 && wave <= 10;
        tallyGroupA.gameObject.SetActive(useTallies);
        tallyGroupB.gameObject.SetActive(wave >= 6 && wave <= 10);
        waveNumberText.gameObject.SetActive(wave > 10);

        if (wave >= 1 && wave <= 5) tallyGroupA.sprite = tallySprites[wave - 1];
        else if (wave <= 10) { tallyGroupA.sprite = tallySprites[4]; tallyGroupB.sprite = tallySprites[wave - 6]; }
        else waveNumberText.text = wave.ToString();

        popTimer = 0f;
        tallyRoot.localScale = Vector3.one * 1.38f;
    }
}
