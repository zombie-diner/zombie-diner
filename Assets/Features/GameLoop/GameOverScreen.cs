using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Controls the scene-placed Game Over panel with the run's stats and a Restart button (or press R / gamepad A).
public class GameOverScreen : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private TextMeshProUGUI reasonText;
    [SerializeField] private TextMeshProUGUI statsText;
    [SerializeField] private Button restartButton;

    [Header("Audio")]
    [SerializeField] private AudioClip gameOverSound;
    [SerializeField, Range(0f, 1f)] private float gameOverVolume = 0.8f;

    private GameManager game;

    private void Awake()
    {
        restartButton.onClick.AddListener(Restart);
        panel.SetActive(false);
    }

    private void Start()
    {
        game = GameManager.Instance;
        game.OnGameOver += Show;
    }

    private void OnDestroy()
    {
        if (game != null) game.OnGameOver -= Show;
    }

    private void Update()
    {
        // Keyboard shortcut, works while the game is paused
        if (panel.activeSelf && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
        {
            Restart();
        }
    }

    private void Show()
    {
        reasonText.text = game.GameOverReason;
        string kills = $"{game.NormalZombiesKilled}/{game.FoodZombiesKilled}/{game.ExplodingZombiesKilled}";
        string bestKills = $"{BestStats.BestNormalKills}/{BestStats.BestFoodKills}/{BestStats.BestExplodingKills}";
        statsText.text =
            $"Reached wave {game.CurrentWave} (Best: {BestStats.BestWave})\n" +
            $"Orders served: {game.OrdersServed} (Best: {BestStats.BestOrdersServed})\n" +
            $"Money: ${game.Money} (Best: ${BestStats.BestMoney})\n" +
            $"Zombies killed (N/F/E): {kills} (Best: {bestKills})\n" +
            $"Total zombies killed: {game.TotalZombiesKilled} (Best: {BestStats.BestTotalKills})";
        panel.SetActive(true);
        SoundManager.Instance.Play(gameOverSound, SoundChannel.Music, gameOverVolume);

        // So a controller can press the button right away
        EventSystem.current.SetSelectedGameObject(restartButton.gameObject);
    }

    private void Restart()
    {
        game.Restart();
    }
}
