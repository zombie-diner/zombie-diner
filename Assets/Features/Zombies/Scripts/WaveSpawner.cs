using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class WaveSpawner : MonoBehaviour
{
    [Header("Prefabs")]
    [SerializeField] ZombieAI normalZombiePrefab;
    [SerializeField] ZombieAI explodingZombiePrefab;
    [SerializeField] ZombieAI foodZombiePrefab;

    [Header("Spawn Points")]
    [SerializeField] Transform[] spawnPoints;

    [Header("Config")]
    [SerializeField] WaveSpawnerConfig tameConfig;
    [SerializeField] WaveSpawnerConfig oppressingConfig;

    WaveSpawnerConfig ActiveConfig =>
        GameSettings.Difficulty == WaveDifficulty.Oppressing ? oppressingConfig : tameConfig;

    public int CurrentWave { get; private set; }
    public bool WaveActive { get; private set; }
    public int AliveCount => alive.Count;

    public event Action<int> OnWaveStarted;

    readonly HashSet<ZombieAI> alive = new HashSet<ZombieAI>();
    readonly List<ZombieAI> spawnQueue = new List<ZombieAI>();
    Coroutine spawnRoutine;

    void OnEnable()  => ZombieAI.ZombieDied += HandleZombieDied;
    void OnDisable() => ZombieAI.ZombieDied -= HandleZombieDied;

    public void StartWave(int wave)
    {
        if (!enabled || WaveActive) return;

        CurrentWave = wave;
        WaveActive = true;
        BuildSpawnQueue(wave);

        Debug.Log($"Wave {wave}: {ActiveConfig.NormalCount(wave)} normal, {ActiveConfig.ExplodingCount(wave)} exploding, {ActiveConfig.FoodZomCount(wave)} food");
        OnWaveStarted?.Invoke(wave);
        spawnRoutine = StartCoroutine(SpawnLoop());
    }

    // clearZombies: also remove every zombie this spawner made (used when a wave ends or on game over)
    public void StopWave(bool clearZombies = false)
    {
        if (spawnRoutine != null) StopCoroutine(spawnRoutine);
        spawnRoutine = null;
        spawnQueue.Clear();
        WaveActive = false;

        if (clearZombies)
        {
            // Destroy directly instead of killing, so exploders don't go off
            foreach (ZombieAI zombie in alive)
            {
                if (zombie != null) Destroy(zombie.gameObject);
            }
            alive.Clear();
        }
    }

    void BuildSpawnQueue(int wave)
    {
        WaveSpawnerConfig cfg = ActiveConfig;
        spawnQueue.Clear();
        for (int i = 0; i < cfg.NormalCount(wave); i++) spawnQueue.Add(normalZombiePrefab);
        for (int i = 0; i < cfg.ExplodingCount(wave); i++) spawnQueue.Add(explodingZombiePrefab);
        for (int i = 0; i < cfg.FoodZomCount(wave); i++) spawnQueue.Add(foodZombiePrefab);

        // Shuffle so exploders are mixed in
        for (int i = spawnQueue.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (spawnQueue[i], spawnQueue[j]) = (spawnQueue[j], spawnQueue[i]);
        }
    }

    // ---- Spawning ----

    float CurrentInterval => ActiveConfig.SpawnIntervalForWave(CurrentWave);
    int CurrentMaxAlive => ActiveConfig.MaxAliveForWave(CurrentWave);

    IEnumerator SpawnLoop()
    {
        while (WaveActive)
        {
            if (spawnQueue.Count == 0) BuildSpawnQueue(CurrentWave);

            // Wait if too many are already in the kitchen
            while (alive.Count >= CurrentMaxAlive) yield return null;

            ZombieAI prefab = spawnQueue[spawnQueue.Count - 1];
            spawnQueue.RemoveAt(spawnQueue.Count - 1);
            Spawn(prefab);

            yield return new WaitForSeconds(CurrentInterval);
        }
        spawnRoutine = null;
    }

    void Spawn(ZombieAI prefab)
    {
        Transform point = spawnPoints[UnityEngine.Random.Range(0, spawnPoints.Length)];

        // Make sure the zombie lands on the NavMesh
        if (!NavMesh.SamplePosition(point.position, out NavMeshHit hit, 2f, NavMesh.AllAreas))
        {
            Debug.LogWarning($"Spawn point {point.name} is not near the NavMesh");
            return;
        }

        ZombieAI zombie = CoopSession.Spawn(prefab, hit.position, point.rotation);
        alive.Add(zombie);
    }

    void HandleZombieDied(ZombieAI zombie)
    {
        alive.Remove(zombie);
    }
}
