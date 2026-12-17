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
    [SerializeField] private GameObject player;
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
    [SerializeField] private int money;
    [Tooltip("Money lost when an order runs out of time")]
    [SerializeField] private int failedOrderPenalty = 10;
    [Tooltip("Game over after this many failed orders in total. 0 = never.")]
    [SerializeField] private int maxFailedOrders = 3;

    [Header("Game Over")]
    [SerializeField] private GameOverMessages gameOverMessages;

    [Header("Audio")]
    [SerializeField] private AudioClip waveStartSound;
    [SerializeField] private float waveStartVolume = 0.7f;
    [SerializeField] private AudioClip waveClearSound;
    [SerializeField] private float waveClearVolume = 0.7f;

    public float PlayerHealth { get; private set; }
    public float MaxPlayerHealth => maxPlayerHealth;
    public bool IsPlayerDead => PlayerHealth <= 0f;

    public GameState State { get; private set; } = GameState.Intermission;
    public int CurrentWave { get; private set; }
    public float IntermissionRemaining => State == GameState.Intermission ? Mathf.Max(0f, intermissionEndTime - Time.time) : 0f;
    public float IntermissionDuration { get; private set; }
    public float IntermissionProgress => IntermissionDuration > 0f ? 1f - Mathf.Clamp01(IntermissionRemaining / IntermissionDuration) : 1f;
    public int Money => money;
    public int OrdersServed { get; private set; }
    public int OrdersFailed { get; private set; }
    public int NormalZombiesKilled { get; private set; }
    public int FoodZombiesKilled { get; private set; }
    public int ExplodingZombiesKilled { get; private set; }
    public int TotalZombiesKilled => NormalZombiesKilled + FoodZombiesKilled + ExplodingZombiesKilled;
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
    }

    private void OnEnable()
    {
        orderManager.OrderServed += HandleOrderServed;
        orderManager.OrderFailed += HandleOrderFailed;
        orderManager.WaveOrdersDone += HandleWaveOrdersDone;
        ZombieAI.ZombieDied += HandleZombieDied;
    }

    private void OnDisable()
    {
        orderManager.OrderServed -= HandleOrderServed;
        orderManager.OrderFailed -= HandleOrderFailed;
        orderManager.WaveOrdersDone -= HandleWaveOrdersDone;
        ZombieAI.ZombieDied -= HandleZombieDied;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Start()
    {
        uiManager.UpdateHealth(PlayerHealth, maxPlayerHealth);
        uiManager.UpdateCash(Money);

        BeginIntermission(firstWaveDelay);
    }

    private void Update()
    {
        if (CoopSession.IsClient || State != GameState.Intermission) return;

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
            uiManager.UpdateWave(text);
        }
    }

    // ---- Waves ----

    private void StartWave(int wave)
    {
        CurrentWave = wave;
        State = GameState.Wave;

        waveSpawner.StartWave(wave);
        orderManager.StartWave(wave);
        uiManager.UpdateWave($"Wave {wave}");
        SoundManager.Instance.Play(waveStartSound, SoundChannel.Sfx, waveStartVolume);

        OnWaveStart?.Invoke(wave);
    }

    private void BeginIntermission(float duration)
    {
        State = GameState.Intermission;
        if (CoopSession.IsHost)
        {
            if (IsPlayerDead)
            {
                PlayerHealth = maxPlayerHealth;
                player.GetComponent<Health>().SetHealth(maxPlayerHealth);
                uiManager.UpdateHealth(PlayerHealth, maxPlayerHealth);
            }
            CoopSession.ReviveGuests(maxPlayerHealth);
        }
        IntermissionDuration = duration;
        intermissionEndTime = Time.time + duration;
        lastCountdownShown = -1;
        OnIntermissionStart?.Invoke(CurrentWave + 1);
    }

    private void HandleWaveOrdersDone()
    {
        if (State != GameState.Wave) return;

        // Every order for this wave is finished: clear the zombies and take a break
        waveSpawner.StopWave(clearZombies: true);
        SoundManager.Instance.Play(waveClearSound, SoundChannel.Sfx, waveClearVolume);
        BeginIntermission(intermissionTime);
    }

    private void HandleZombieDied(ZombieAI zombie)
    {
        if (State == GameState.GameOver) return;

        if (zombie is FoodZombie) FoodZombiesKilled++;
        else if (zombie is ExplosionZombie) ExplodingZombiesKilled++;
        else NormalZombiesKilled++;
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
            GameOver(gameOverMessages.RandomTooManyFailedOrders());
        }
    }

    public void AddMoney(int amount)
    {
        money = Mathf.Max(0, money + amount);
        uiManager.UpdateCash(Money);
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

    internal void SyncLocalPlayerHealth(float newHealth)
    {
        PlayerHealth = Mathf.Clamp(newHealth, 0f, maxPlayerHealth);
        uiManager.UpdateHealth(PlayerHealth, maxPlayerHealth);
        if (IsPlayerDead)
        {
            if (CoopSession.IsHost) player.GetComponent<CoopPlayer>().DropHeld();
            CheckTeamDefeat();
        }
    }

    public void DamagePlayer(float amount)
    {
        if (IsPlayerDead || State == GameState.GameOver) return;
        SyncLocalPlayerHealth(PlayerHealth - Mathf.Max(0f, amount));
    }

    internal void CheckTeamDefeat()
    {
        if (IsPlayerDead && !CoopSession.HasLivingGuests)
            GameOver(CoopSession.IsHost ? "The zombies got the team" : gameOverMessages.RandomPlayerDied());
    }

    internal void ApplyCoopState(CoopWorldSnapshot snapshot)
    {
        GameState previous = State;
        int previousWave = CurrentWave;
        State = snapshot.state;
        CurrentWave = snapshot.wave;
        money = snapshot.cash;
        OrdersServed = snapshot.served;
        OrdersFailed = snapshot.failed;
        GameOverReason = snapshot.reason;
        PlayerHealth = snapshot.localHealth;
        intermissionEndTime = Time.time + snapshot.remaining;

        uiManager.UpdateCash(Money);
        uiManager.UpdateHealth(snapshot.localHealth, maxPlayerHealth);
        uiManager.UpdateWave(State == GameState.Intermission
            ? $"Wave {CurrentWave + 1} in {Mathf.CeilToInt(snapshot.remaining)}"
            : $"Wave {CurrentWave}");

        if (State == GameState.Wave && (previous != State || previousWave != CurrentWave))
        {
            SoundManager.Instance.Play(waveStartSound, SoundChannel.Sfx, waveStartVolume);
            OnWaveStart?.Invoke(CurrentWave);
        }
        if (State == GameState.Intermission && previous == GameState.Wave)
        {
            SoundManager.Instance.Play(waveClearSound, SoundChannel.Sfx, waveClearVolume);
            OnIntermissionStart?.Invoke(CurrentWave + 1);
        }
        if (State == GameState.GameOver && previous != State) OnGameOver?.Invoke();

    }

    public bool CanHeal => State != GameState.GameOver && !IsPlayerDead && PlayerHealth < maxPlayerHealth;

    public void HealPlayer(float amount)
    {
        if (!CanHeal) return;

        PlayerHealth = Mathf.Min(maxPlayerHealth, PlayerHealth + Mathf.Max(0f, amount));
        uiManager.UpdateHealth(PlayerHealth, maxPlayerHealth);
    }

    // ---- Game over ----

    private void GameOver(string reason)
    {
        if (State == GameState.GameOver) return;

        State = GameState.GameOver;
        GameOverReason = reason;
        BestStats.RecordRun(CurrentWave, OrdersServed, Money, NormalZombiesKilled, FoodZombiesKilled, ExplodingZombiesKilled);

        waveSpawner.StopWave();
        orderManager.Stop();
        SetPlayerControlsEnabled(false);

        Time.timeScale = 0f; // freeze everything behind the game over screen
        OnGameOver?.Invoke();
    }

    public static bool ShowStartMenuOnLoad { get; set; } = true;

    public void Restart(bool showStartMenu = false)
    {
        ShowStartMenuOnLoad = showStartMenu || CoopSession.IsOnline;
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

    public void SetPlayerControlsEnabled(bool enabled)
    {
        // Turn off/on everything that lets the player act
        foreach (MonoBehaviour script in player.GetComponents<MonoBehaviour>())
        {
            if (script is PlayerMovement || script is PlayerAiming || script is PlayerShooting ||
                script is PlayerCarry || script is PlayerInteractor)
            {
                script.enabled = enabled;
            }
        }
    }
}
