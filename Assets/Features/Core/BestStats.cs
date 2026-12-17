using UnityEngine;

// Saved personal-best run stats, persisted across sessions via PlayerPrefs.
public static class BestStats
{
    const string BestWaveKey = "stats.bestWave";
    const string BestOrdersServedKey = "stats.bestOrdersServed";
    const string BestMoneyKey = "stats.bestMoney";
    const string BestTotalKillsKey = "stats.bestTotalKills";
    const string BestNormalKillsKey = "stats.bestNormalKills";
    const string BestFoodKillsKey = "stats.bestFoodKills";
    const string BestExplodingKillsKey = "stats.bestExplodingKills";

    public static int BestWave { get; private set; }
    public static int BestOrdersServed { get; private set; }
    public static int BestMoney { get; private set; }
    public static int BestNormalKills { get; private set; }
    public static int BestFoodKills { get; private set; }
    public static int BestExplodingKills { get; private set; }
    public static int BestTotalKills { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Load()
    {
        BestWave = PlayerPrefs.GetInt(BestWaveKey, 0);
        BestOrdersServed = PlayerPrefs.GetInt(BestOrdersServedKey, 0);
        BestMoney = PlayerPrefs.GetInt(BestMoneyKey, 0);
        BestNormalKills = PlayerPrefs.GetInt(BestNormalKillsKey, 0);
        BestFoodKills = PlayerPrefs.GetInt(BestFoodKillsKey, 0);
        BestExplodingKills = PlayerPrefs.GetInt(BestExplodingKillsKey, 0);
        BestTotalKills = PlayerPrefs.GetInt(BestTotalKillsKey, 0);
    }

    public static void RecordRun(int wave, int ordersServed, int money, int normalKills, int foodKills, int explodingKills)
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

        int totalKills = normalKills + foodKills + explodingKills;
        if (totalKills > BestTotalKills)
        {
            BestNormalKills = normalKills;
            BestFoodKills = foodKills;
            BestExplodingKills = explodingKills;
            BestTotalKills = totalKills;
            PlayerPrefs.SetInt(BestNormalKillsKey, BestNormalKills);
            PlayerPrefs.SetInt(BestFoodKillsKey, BestFoodKills);
            PlayerPrefs.SetInt(BestExplodingKillsKey, BestExplodingKills);
            PlayerPrefs.SetInt(BestTotalKillsKey, BestTotalKills);
            changed = true;
        }

        if (changed) PlayerPrefs.Save();
    }
}
