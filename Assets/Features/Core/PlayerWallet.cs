using System;
using UnityEngine;

public sealed class PlayerWallet : MonoBehaviour
{
    public int Balance { get; private set; }
    public event Action<int> BalanceChanged;
    public event Action<int> CashEarned;

    public void Earn(int amount)
    {
        if (amount <= 0) return;
        Balance += amount;
        BalanceChanged?.Invoke(Balance);
        CashEarned?.Invoke(amount);
    }

    public bool TrySpend(int cost)
    {
        if (cost <= 0 || cost > Balance) return false;

        Balance -= cost;
        BalanceChanged?.Invoke(Balance);
        return true;
    }
}
