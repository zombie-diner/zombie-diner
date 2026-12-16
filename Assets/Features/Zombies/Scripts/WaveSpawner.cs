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

    [Header("Normal Zombies")]
    [SerializeField] int startNormalCount = 4;
    [SerializeField] int normalPerWave = 2;

    [Header("Exploding Zombies")]
    [SerializeField] int explodingStartWave = 6;
    [SerializeField] int explodingPerWave = 1;

    [Header("Food Zombies")]
    [SerializeField] int foodZomStartWave = 4;
    [SerializeField] int foodZomPerWave = 1;

    [Header("Pacing")]
    [SerializeField] float spawnInterval = 1.5f;
    [SerializeField] int maxAlive = 8;

    [Header("Testing (GameManager turns this off when it runs the waves)")]
    [SerializeField] bool autoStartNextWave = true;
    [SerializeField] float timeBetweenWaves = 5f;

    // When true (set by GameManager), zombies keep coming until StopWave is called,
    // instead of the wave ending when the last zombie dies. Orders end the wave instead.
    bool continuous;

    public int CurrentWave { get; private set; }
    public bool WaveActive { get; private set; }
    public int AliveCount => alive.Count;

    public event Action<int> OnWaveStarted;
    public event Action<int> OnWaveCleared;

    readonly HashSet<ZombieAI> alive = new HashSet<ZombieAI>();
    readonly List<ZombieAI> spawnQueue = new List<ZombieAI>();
    Coroutine spawnRoutine;

    void OnEnable()  => ZombieAI.ZombieDied += HandleZombieDied;
    void OnDisable() => ZombieAI.ZombieDied -= HandleZombieDied;

    void Start()
    {
        if (autoStartNextWave) StartNextWave();
    }

    // ---- Public API: GameManager calls these ----

    // GameManager calls this in Awake so the spawner doesn't start waves on its own
    public void UseGameManagerControl()
    {
        autoStartNextWave = false;
        continuous = true;
    }

    public void StartNextWave() => StartWave(CurrentWave + 1);

    public void StartWave(int wave)
    {
        if (!enabled || WaveActive) return;

        CurrentWave = wave;
        WaveActive = true;
        BuildSpawnQueue(wave);

        Debug.Log($"Wave {wave}: {NormalCount(wave)} normal, {ExplodingCount(wave)} exploding, {FoodZomCount(wave)} food");
        OnWaveStarted?.Invoke(wave);
        if (UIManager.Instance != null) UIManager.Instance.UpdateWave($"Wave {wave}");
        spawnRoutine = StartCoroutine(SpawnLoop());
    }

    // clearZombies: also remove every zombie this spawner made (used when a wave ends or on game over)
    public void StopWave(bool clearZombies = false)
    {
        CancelInvoke(nameof(StartNextWave));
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

    // ---- Wave math ----

    int NormalCount(int wave) => startNormalCount + normalPerWave * (wave - 1);

    int ExplodingCount(int wave) =>
        wave < explodingStartWave ? 0 : explodingPerWave * (wave - explodingStartWave + 1);

    int FoodZomCount(int wave) =>
        wave < foodZomStartWave ? 0 : foodZomPerWave * (wave - foodZomStartWave + 1);

    void BuildSpawnQueue(int wave)
    {
        spawnQueue.Clear();
        for (int i = 0; i < NormalCount(wave); i++) spawnQueue.Add(normalZombiePrefab);
        for (int i = 0; i < ExplodingCount(wave); i++) spawnQueue.Add(explodingZombiePrefab);
        for (int i = 0; i < FoodZomCount(wave); i++) spawnQueue.Add(foodZombiePrefab);

        // Shuffle so exploders are mixed in
        for (int i = spawnQueue.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (spawnQueue[i], spawnQueue[j]) = (spawnQueue[j], spawnQueue[i]);
        }
    }

    // ---- Spawning ----

    // Each wave zombies come a bit faster (never under 2s apart) and more can be alive at once (12 at most)
    float CurrentInterval => Mathf.Max(2f, spawnInterval - 0.4f * (CurrentWave - 1));
    int CurrentMaxAlive => Mathf.Min(12, maxAlive + (CurrentWave - 1));

    IEnumerator SpawnLoop()
    {
        while (spawnQueue.Count > 0)
        {
            // Continuous mode: when this wave's zombies have all spawned, start another batch
            if (continuous && spawnQueue.Count == 1)
            {
                ZombieAI last = spawnQueue[0];
                BuildSpawnQueue(CurrentWave);
                spawnQueue.Add(last);
            }

            // Wait if too many are already in the kitchen
            while (alive.Count >= CurrentMaxAlive) yield return null;

            ZombieAI prefab = spawnQueue[spawnQueue.Count - 1];
            spawnQueue.RemoveAt(spawnQueue.Count - 1);
            Spawn(prefab);

            yield return new WaitForSeconds(CurrentInterval);
        }
        spawnRoutine = null;
        CheckWaveCleared();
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

        ZombieAI zombie = Instantiate(prefab, hit.position, point.rotation);
        alive.Add(zombie);
    }

    void HandleZombieDied(ZombieAI zombie)
    {
        // Only count zombies this spawner made (ignores ones placed by hand in the scene)
        if (alive.Remove(zombie)) CheckWaveCleared();
    }

    void CheckWaveCleared()
    {
        if (!WaveActive || spawnQueue.Count > 0 || alive.Count > 0) return;

        WaveActive = false;
        if (spawnRoutine != null) { StopCoroutine(spawnRoutine); spawnRoutine = null; }
        Debug.Log($"Wave {CurrentWave} cleared!");
        OnWaveCleared?.Invoke(CurrentWave);

        if (autoStartNextWave) Invoke(nameof(StartNextWave), timeBetweenWaves);
    }
}