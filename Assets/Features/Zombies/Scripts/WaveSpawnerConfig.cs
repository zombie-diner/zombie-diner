using UnityEngine;

[CreateAssetMenu(fileName = "WaveSpawnerConfig", menuName = "Zombies/Wave Spawner Config")]
public class WaveSpawnerConfig : ScriptableObject
{
    [Header("Normal Zombies")]
    [Min(0)] public int startNormalCount = 3;
    [Min(0)] public int normalPerWave = 1;

    [Header("Exploding Zombies")]
    [Min(1)] public int explodingStartWave = 1;
    [Min(0)] public int explodingPerWave = 1;

    [Header("Food Zombies")]
    [Min(1)] public int foodZomStartWave = 1;
    [Min(0)] public int foodZomPerWave = 1;

    [Header("Pacing")]
    [Min(0.1f)] public float spawnInterval = 4f;
    [Min(0f)] public float intervalReductionPerWave = 0.4f;
    [Min(0.1f)] public float minSpawnInterval = 1.5f;
    [Min(1)] public int maxAlive = 10;
    [Min(0)] public int maxAlivePerWave = 1;
    [Min(1)] public int maxAliveCap = 16;

    public int NormalCount(int wave) => startNormalCount + normalPerWave * (wave - 1);

    public int ExplodingCount(int wave) =>
        wave < explodingStartWave ? 0 : explodingPerWave * (wave - explodingStartWave + 1);

    public int FoodZomCount(int wave) =>
        wave < foodZomStartWave ? 0 : foodZomPerWave * (wave - foodZomStartWave + 1);

    public float SpawnIntervalForWave(int wave) =>
        Mathf.Max(minSpawnInterval, spawnInterval - intervalReductionPerWave * (wave - 1));

    public int MaxAliveForWave(int wave) =>
        Mathf.Min(maxAliveCap, maxAlive + maxAlivePerWave * (wave - 1));
}
