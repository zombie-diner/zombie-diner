using System;
using UnityEngine;

public sealed class RevenueQuota : MonoBehaviour
{
    [SerializeField] private PlayerWallet wallet;
    [SerializeField, Min(1)] private int firstWaveTarget = 15;
    [SerializeField, Min(0)] private int increasePerWave = 10;
    [SerializeField, Min(1f)] private float timeLimit = 75f;

    public int Earned { get; private set; }
    public int Target { get; private set; }
    public float EndsAt { get; private set; }
    public bool IsRunning { get; private set; }
    public bool IsMet => Earned >= Target;

    public event Action Met;
    public event Action Expired;

    private void OnEnable() => wallet.CashEarned += RecordRevenue;

    private void OnDisable()
    {
        wallet.CashEarned -= RecordRevenue;
        StopTracking();
    }

    public void Begin(int wave)
    {
        StopTracking();
        Earned = 0;
        Target = firstWaveTarget + (wave - 1) * increasePerWave;
        EndsAt = Time.time + timeLimit;
        IsRunning = true;
        Invoke(nameof(Expire), timeLimit);
    }

    public void StopTracking()
    {
        IsRunning = false;
        CancelInvoke(nameof(Expire));
    }

    private void RecordRevenue(int amount)
    {
        if (!IsRunning) return;

        bool wasMet = IsMet;
        Earned += amount;
        if (!wasMet && IsMet)
        {
            CancelInvoke(nameof(Expire));
            Met?.Invoke();
        }
    }

    private void Expire()
    {
        StopTracking();
        Expired?.Invoke();
    }
}
