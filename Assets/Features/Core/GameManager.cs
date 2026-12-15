using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum GameState { Intermission, Wave, GameOver }

// Runs the game loop:
//   break -> Wave N (zombies keep coming + N orders) -> all orders served or failed -> break -> Wave N+1 ...
// Game over when the player dies or too many orders fail.
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Player")]
    [SerializeField, Min(1f)] private float maxPlayerHealth = 100f;
    [SerializeField] private UIManager uiManager;

    [Header("Game Loop")]
    [SerializeField] private WaveSpawner waveSpawner;
    [SerializeField] private OrderManager orderManager;
    [Tooltip("Seconds before wave 1 starts")]
    [SerializeField] private float firstWaveDelay = 5f;
    [Tooltip("Seconds of break between waves")]
    [SerializeField] private float intermissionTime = 10f;

    [Header("Money & Orders")]
    [SerializeField] private int startingMoney = 0;
    [Tooltip("Money lost when an order runs out of time")]
    [SerializeField] private int failedOrderPenalty = 10;
    [Tooltip("Game over after this many failed orders in total. 0 = never.")]
    [SerializeField] private int maxFailedOrders = 3;

    public float PlayerHealth { get; private set; }
    public bool IsPlayerDead => PlayerHealth <= 0f;

    public GameState State { get; private set; } = GameState.Intermission;
    public int CurrentWave { get; private set; }
    public int Money { get; private set; }
    public int OrdersServed { get; private set; }
    public int OrdersFailed { get; private set; }
    public int MaxFailedOrders => maxFailedOrders;
    public string GameOverReason { get; private set; }

    public event Action<int> OnWaveStart;          // wave number
    public event Action<int> OnIntermissionStart;  // the wave that comes next
    public event Action OnGameOver;
    public event Action<int> OnMoneyChanged;

    private float intermissionEndTime;
    private int lastCountdownShown = -1;

    private void Awake()
    {
        Instance = this;
        Time.timeScale = 1f; // in case the last game ended paused

        PlayerHealth = maxPlayerHealth;
        Money = startingMoney;

        // If the fields weren't filled in, use the ones in the scene
        if (waveSpawner == null) waveSpawner = FindAnyObjectByType<WaveSpawner>();
        if (orderManager == null) orderManager = FindAnyObjectByType<OrderManager>();

        // The game manager decides when waves start and end now
        if (waveSpawner != null) waveSpawner.UseGameManagerControl();
    }

    private void OnEnable()
    {
        if (orderManager == null) return;
        orderManager.OrderServed += HandleOrderServed;
        orderManager.OrderFailed += HandleOrderFailed;
        orderManager.WaveOrdersDone += HandleWaveOrdersDone;
    }

    private void OnDisable()
    {
        if (orderManager == null) return;
        orderManager.OrderServed -= HandleOrderServed;
        orderManager.OrderFailed -= HandleOrderFailed;
        orderManager.WaveOrdersDone -= HandleWaveOrdersDone;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Start()
    {
        if (uiManager != null)
        {
            uiManager.UpdateHealth(PlayerHealth, maxPlayerHealth);
            uiManager.UpdateCash(Money);
        }

        // Screens that build themselves; add them if nobody put them in the scene
        if (FindAnyObjectByType<OrderTicketsUI>() == null) new GameObject("OrderTicketsUI").AddComponent<OrderTicketsUI>();
        if (FindAnyObjectByType<GameOverScreen>() == null) new GameObject("GameOverScreen").AddComponent<GameOverScreen>();

        if (orderManager == null) Debug.LogWarning("GameManager: no OrderManager assigned, waves will never end.");
        BeginIntermission(firstWaveDelay);
    }

    private void Update()
    {
        if (State != GameState.Intermission) return;

        float remaining = intermissionEndTime - Time.time;
        if (remaining <= 0f)
        {
            StartWave(CurrentWave + 1);
            return;
        }

        // Only touch the text when the whole second changes
        int seconds = Mathf.CeilToInt(remaining);
        if (seconds != lastCountdownShown)
        {
            lastCountdownShown = seconds;
            string text = CurrentWave == 0
                ? $"Get ready! Wave 1 in {seconds}"
                : $"Wave {CurrentWave} done! Next wave in {seconds}";
            if (uiManager != null) uiManager.UpdateWave(text);
        }
    }

    // ---- Waves ----

    private void StartWave(int wave)
    {
        CurrentWave = wave;
        State = GameState.Wave;

        if (waveSpawner != null) waveSpawner.StartWave(wave);
        if (orderManager != null) orderManager.StartWave(wave);
        if (uiManager != null) uiManager.UpdateWave($"Wave {wave}");

        OnWaveStart?.Invoke(wave);
    }

    private void BeginIntermission(float duration)
    {
        State = GameState.Intermission;
        intermissionEndTime = Time.time + duration;
        lastCountdownShown = -1;
        OnIntermissionStart?.Invoke(CurrentWave + 1);
    }

    private void HandleWaveOrdersDone()
    {
        if (State != GameState.Wave) return;

        // Every order for this wave is finished: clear the zombies and take a break
        if (waveSpawner != null) waveSpawner.StopWave(clearZombies: true);
        BeginIntermission(intermissionTime);
    }

    // ---- Orders & money ----

    private void HandleOrderServed(Order order)
    {
        OrdersServed++;
        AddMoney(order.Recipe.reward);
    }

    private void HandleOrderFailed(Order order)
    {
        OrdersFailed++;
        AddMoney(-failedOrderPenalty);

        if (maxFailedOrders > 0 && OrdersFailed >= maxFailedOrders)
        {
            GameOver("Too many orders ran out of time");
        }
    }

    public void AddMoney(int amount)
    {
        Money = Mathf.Max(0, Money + amount);
        if (uiManager != null) uiManager.UpdateCash(Money);
        OnMoneyChanged?.Invoke(Money);
    }

    // Pays if there's enough money. Returns false (and takes nothing) if there isn't.
    public bool TrySpend(int amount)
    {
        if (State == GameState.GameOver || Money < amount) return false;
        AddMoney(-amount);
        return true;
    }

    // ---- Player ----

    public void DamagePlayer(float amount)
    {
        if (IsPlayerDead || State == GameState.GameOver) return;

        PlayerHealth = Mathf.Max(0f, PlayerHealth - Mathf.Max(0f, amount));
        if (uiManager != null) uiManager.UpdateHealth(PlayerHealth, maxPlayerHealth);

        if (IsPlayerDead) GameOver("The zombies got you");
    }

    public bool CanHeal => State != GameState.GameOver && !IsPlayerDead && PlayerHealth < maxPlayerHealth;

    public void HealPlayer(float amount)
    {
        if (!CanHeal) return;

        PlayerHealth = Mathf.Min(maxPlayerHealth, PlayerHealth + Mathf.Max(0f, amount));
        if (uiManager != null) uiManager.UpdateHealth(PlayerHealth, maxPlayerHealth);
    }

    // ---- Game over ----

    private void GameOver(string reason)
    {
        if (State == GameState.GameOver) return;

        State = GameState.GameOver;
        GameOverReason = reason;

        if (waveSpawner != null) waveSpawner.StopWave();
        if (orderManager != null) orderManager.Stop();
        DisablePlayer();

        Time.timeScale = 0f; // freeze everything behind the game over screen
        OnGameOver?.Invoke();
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        Scene scene = SceneManager.GetActiveScene();

#if UNITY_EDITOR
        // Works in Play mode even if the scene isn't in the Build Profile's scene list
        UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
            scene.path, new LoadSceneParameters(LoadSceneMode.Single));
#else
        SceneManager.LoadScene(scene.buildIndex);
#endif
    }

    private void DisablePlayer()
    {
        GameObject player = GameObject.FindWithTag("Player");
        if (player == null) return;

        // Turn off everything that lets the player act
        foreach (MonoBehaviour script in player.GetComponents<MonoBehaviour>())
        {
            if (script is PlayerMovement || script is PlayerAiming || script is PlayerShooting ||
                script is PlayerCarry || script is PlayerChop)
            {
                script.enabled = false;
            }
        }
    }
}
