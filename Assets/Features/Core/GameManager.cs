using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    [SerializeField] private Health player;
    [SerializeField, Min(0f)] private float deathRestartDelay = 1.5f;
    [SerializeField] private UIManager uiManager;
    [SerializeField] private WaveSpawner waveSpawner;
    [SerializeField, Min(0f)] private float timeBetweenWaves = 5f;
    [SerializeField] private RevenueQuota revenueQuota;

    private bool zombiesCleared;

    public bool IsIntermission { get; private set; }
    public float IntermissionEndsAt { get; private set; }

    private void OnEnable()
    {
        if (player != null)
        {
            player.Changed += UpdateHealthHud;
            player.Died += EndRun;
        }
        if (revenueQuota != null)
        {
            revenueQuota.Met += TryBeginIntermission;
            revenueQuota.Expired += HandleQuotaExpired;
        }
        if (waveSpawner == null) return;
        waveSpawner.OnWaveStarted += HandleWaveStarted;
        waveSpawner.OnWaveCleared += HandleWaveCleared;
    }

    private void OnDisable()
    {
        if (player != null)
        {
            player.Changed -= UpdateHealthHud;
            player.Died -= EndRun;
        }
        if (revenueQuota != null)
        {
            revenueQuota.Met -= TryBeginIntermission;
            revenueQuota.Expired -= HandleQuotaExpired;
        }
        CancelInvoke(nameof(StartNextWave));
        if (waveSpawner == null) return;
        waveSpawner.OnWaveStarted -= HandleWaveStarted;
        waveSpawner.OnWaveCleared -= HandleWaveCleared;
    }

    private void Start()
    {
        if (player != null) UpdateHealthHud(player.Current, player.Maximum);
        if (waveSpawner != null) StartNextWave();
    }

    private void StartNextWave()
    {
        waveSpawner.StartNextWave();
    }

    private void HandleWaveStarted(int wave)
    {
        zombiesCleared = false;
        IsIntermission = false;
        if (revenueQuota != null) revenueQuota.Begin(wave);
        if (uiManager != null) uiManager.UpdateWave($"Wave {wave}");
    }

    private void HandleWaveCleared(int wave)
    {
        zombiesCleared = true;
        TryBeginIntermission();
    }

    private void TryBeginIntermission()
    {
        if (!zombiesCleared || IsIntermission || (revenueQuota != null && !revenueQuota.IsMet)) return;

        if (revenueQuota != null) revenueQuota.StopTracking();
        IsIntermission = true;
        IntermissionEndsAt = Time.time + timeBetweenWaves;
        Invoke(nameof(StartNextWave), timeBetweenWaves);
    }

    private void HandleQuotaExpired()
    {
        if (uiManager != null) uiManager.UpdateWave("Revenue quota missed");
        player.TakeDamage(player.Current, gameObject);
    }

    private void UpdateHealthHud(float current, float maximum)
    {
        if (uiManager != null) uiManager.UpdateHealth(current, maximum);
    }

    private void EndRun()
    {
        IsIntermission = false;
        CancelInvoke(nameof(StartNextWave));
        if (revenueQuota != null) revenueQuota.StopTracking();
        if (waveSpawner != null) waveSpawner.StopWave();
        Invoke(nameof(RestartScene), deathRestartDelay);
    }

    public void RestartScene()
    {
        SceneManager.LoadScene(gameObject.scene.buildIndex);
    }
}
