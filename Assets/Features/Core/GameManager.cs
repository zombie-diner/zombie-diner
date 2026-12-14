using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    [SerializeField, Min(1f)] private float maxPlayerHealth = 100f;
    [SerializeField, Min(0f)] private float deathRestartDelay = 1.5f;
    [SerializeField] private UIManager uiManager;

    public float PlayerHealth { get; private set; }
    public bool IsPlayerDead => PlayerHealth <= 0f;
    public event Action PlayerDied;

    private void Awake()
    {
        PlayerHealth = maxPlayerHealth;
    }

    private void Start()
    {
        uiManager.UpdateHealth(PlayerHealth, maxPlayerHealth);
    }

    public void DamagePlayer(float amount)
    {
        if (IsPlayerDead) return;
        PlayerHealth = Mathf.Max(0f, PlayerHealth - Mathf.Max(0f, amount));
        uiManager.UpdateHealth(PlayerHealth, maxPlayerHealth);
        if (IsPlayerDead)
        {
            PlayerDied?.Invoke();
            Invoke(nameof(RestartScene), deathRestartDelay);
        }
    }

    public void RestartScene()
    {
        SceneManager.LoadScene(gameObject.scene.buildIndex);
    }
}
