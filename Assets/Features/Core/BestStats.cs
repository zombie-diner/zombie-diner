using UnityEngine;

// Saved personal-best run stats, persisted across sessions via PlayerPrefs.
public static class BestStats
{
    const string BestWaveKey = "stats.bestWave";
    const string BestOrdersServedKey = "stats.bestOrdersServed";
    const string BestMoneyKey = "stats.bestMoney";

    public static int BestWave { get; private set; }
    public static int BestOrdersServed { get; private set; }
    public static int BestMoney { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Load()
    {
        BestWave = PlayerPrefs.GetInt(BestWaveKey, 0);
        BestOrdersServed = PlayerPrefs.GetInt(BestOrdersServedKey, 0);
        BestMoney = PlayerPrefs.GetInt(BestMoneyKey, 0);
    }

    public static void RecordRun(int wave, int ordersServed, int money)
    {
        bool changed = false;

        if (wave > BestWave)
        {
            BestWave = wave;
            PlayerPrefs.SetInt(BestWaveKey, BestWave);
            changed = true;
        }

        if (ordersServed > BestOrdersServed)
        {
            BestOrdersServed = ordersServed;
            PlayerPrefs.SetInt(BestOrdersServedKey, BestOrdersServed);
            changed = true;
        }

        if (money > BestMoney)
        {
            BestMoney = money;
            PlayerPrefs.SetInt(BestMoneyKey, BestMoney);
            changed = true;
        }

        if (changed) PlayerPrefs.Save();
    }
}
