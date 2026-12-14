using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    [SerializeField, Min(1f)] private float maxPlayerHealth = 100f;
    [SerializeField, Min(0f)] private float deathRestartDelay = 1.5f;
    [SerializeField] private UIManager uiManager;
    [SerializeField] private WaveSpawner waveSpawner;
    [SerializeField, Min(0f)] private float timeBetweenWaves = 5f;

    public float PlayerHealth { get; private set; }
    public bool IsPlayerDead => PlayerHealth <= 0f;
    public event Action PlayerDied;

    private void Awake()
    {
        PlayerHealth = maxPlayerHealth;
    }

    private void OnEnable()
    {
        if (waveSpawner == null) return;
        waveSpawner.OnWaveStarted += HandleWaveStarted;
        waveSpawner.OnWaveCleared += HandleWaveCleared;
    }

    private void OnDisable()
    {
        if (waveSpawner == null) return;
        waveSpawner.OnWaveStarted -= HandleWaveStarted;
        waveSpawner.OnWaveCleared -= HandleWaveCleared;
        CancelInvoke(nameof(StartNextWave));
    }

    private void Start()
    {
        UpdateHealthHud();
        if (waveSpawner != null) StartNextWave();
    }

    private void StartNextWave()
    {
        waveSpawner.StartNextWave();
    }

    private void HandleWaveStarted(int wave)
    {
        if (uiManager != null) uiManager.UpdateWave($"Wave {wave}");
    }

    private void HandleWaveCleared(int wave)
    {
        Invoke(nameof(StartNextWave), timeBetweenWaves);
    }

    private void UpdateHealthHud()
    {
        if (uiManager != null) uiManager.UpdateHealth(PlayerHealth, maxPlayerHealth);
    }

    public void DamagePlayer(float amount)
    {
        if (IsPlayerDead) return;
        PlayerHealth = Mathf.Max(0f, PlayerHealth - Mathf.Max(0f, amount));
        UpdateHealthHud();
        if (IsPlayerDead)
        {
            CancelInvoke(nameof(StartNextWave));
            if (waveSpawner != null) waveSpawner.StopWave();
            PlayerDied?.Invoke();
            Invoke(nameof(RestartScene), deathRestartDelay);
        }
    }

    public void RestartScene()
    {
        SceneManager.LoadScene(gameObject.scene.buildIndex);
    }
}
