using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;
using Random = UnityEngine.Random;

public class WaveManager : MonoBehaviour
{
    [Header("Spawn Configuration")]
    [SerializeField] private float spawnDistance = 12f;
    public float spawnStagger = 0.5f;
    [SerializeField] private int baseEnemiesPerWave = 8;
    [SerializeField] private float extraEnemyEveryDifficulty = 0.35f;

    // --- State ---
    public int CurrentWave { get; private set; } = 1;
    public int MaxWaves { get; private set; } = 10;
    
    private readonly HashSet<EnemyBase> waveEnemies = new HashSet<EnemyBase>();
    private bool waveActive;
    private bool spawningWave;
#if UNITY_EDITOR
    private bool clearingWaveForTest;
#endif
    private bool tookDamageThisWave = false;
    public BossBase ActiveBoss { get; private set; }
    public int RegularKills { get; private set; }

    public event Action<int> OnWaveFinished;

    // --- Biome Data ---
    private List<GameObject> commonEnemyPool;
    private BossBase bossPrefab;

    private void OnEnable() => EnemyBase.OnEnemyKilled += HandleEnemyDeath;
    private void OnDisable() => EnemyBase.OnEnemyKilled -= HandleEnemyDeath;

    // ---------------------------------------------------------
    // INITIALIZATION
    // ---------------------------------------------------------
    public void InitializeBiome(BiomeData currentBiome)
    {
        commonEnemyPool = currentBiome.commonEnemies;
         
        // Setup Wave Counters for this Biome
        MaxWaves = Mathf.Max(1, currentBiome.wavesToClear);
        CurrentWave = 1;
        
        GameObject selectedBoss = currentBiome.bossPool != null && currentBiome.bossPool.Count > 0
            ? currentBiome.bossPool[Random.Range(0, currentBiome.bossPool.Count)]
            : null;
        bossPrefab = selectedBoss != null ? selectedBoss.GetComponent<BossBase>() : null;
    }

    // ---------------------------------------------------------
    // WAVE EXECUTION (Called by GameDirector when timer hits 0)
    // ---------------------------------------------------------
    public void TriggerWave(float difficultyMultiplier)
    {
        if (waveActive || ActiveBoss != null || CurrentWave > MaxWaves)
        {
            return;
        }

        waveActive = true;
        spawningWave = true;
        GameDirector.Instance.NotifyWaveStarted();

        int count = CalculateWaveEnemyCount(difficultyMultiplier);
        StartCoroutine(SpawnRoutine(count, difficultyMultiplier));
    }

    private IEnumerator SpawnRoutine(int count, float difficulty)
    {
        for (int i = 0; i < count; i++)
        {
            // Pause spawning if player enters shop
            if (GameDirector.Instance.IsPaused) yield return new WaitUntil(() => !GameDirector.Instance.IsPaused);

            SpawnBiomeEnemy(difficulty);
            if (i + 1 < count)
            {
                yield return new WaitForSeconds(spawnStagger);
            }
        }

        spawningWave = false;
        TryFinishWave();
    }

    public void SpawnBiomeEnemy(float difficulty)
    {
        if (commonEnemyPool == null || commonEnemyPool.Count == 0) return;

        Vector2 randomDir = Random.insideUnitCircle.normalized;
        Vector3 spawnPos = (Vector3)(randomDir * spawnDistance);

        // Decide Common vs Elite
        GameObject prefabToSpawn;

        prefabToSpawn = commonEnemyPool[Random.Range(0, commonEnemyPool.Count)];

        SpawnTrackedEnemy(prefabToSpawn, spawnPos, difficulty);
    }

    public bool HasBossAvailable()
    {
        return bossPrefab != null;
    }

    public void StartBossEncounter(float difficulty, PortalOfferResult offer, Vector3 spawnPosition, PortalFightBarrier arena = null)
    {
        if (ActiveBoss != null || bossPrefab == null)
        {
            return;
        }

        ActiveBoss = Instantiate(bossPrefab, spawnPosition, Quaternion.identity);
        if (ActiveBoss is KitGuardian guardian) guardian.SetArena(arena);
        ActiveBoss.ApplyDifficultyScaling(difficulty);
        ActiveBoss.ApplyBossTier(offer.bossTier);
        ActiveBoss.SetKillRewards(0, EnemyStats.expReward * 2f);
        GameDirector.Instance.NotifyWaveStarted();
    }

    public void SpawnEnemyAroundPlayer(float difficulty, float distance = 8f, List<Vector2> spawnPoints = null)
    {
        if (commonEnemyPool == null || commonEnemyPool.Count == 0) return;

        Vector3 playerPos = PlayerController.Instance.transform.position;
        Vector3 spawnPos;

        if (spawnPoints != null && spawnPoints.Count > 0)
        {
            Vector2 randomPoint = spawnPoints[Random.Range(0, spawnPoints.Count)];
            spawnPos = playerPos + (Vector3)randomPoint.normalized * distance;
        }
        else
        {
            Vector2 randomDir = Random.insideUnitCircle.normalized;
            spawnPos = playerPos + (Vector3)(randomDir * distance);
        }

        GameObject prefabToSpawn = commonEnemyPool[Random.Range(0, commonEnemyPool.Count)];

        SpawnTrackedEnemy(prefabToSpawn, spawnPos, difficulty);
    }

    private void SpawnTrackedEnemy(GameObject prefab, Vector3 position, float difficulty)
    {
        if (prefab == null || !prefab.TryGetComponent<EnemyBase>(out EnemyBase enemyPrefab)) return;

        EnemyBase enemy = Instantiate(enemyPrefab, position, Quaternion.identity);
        enemy.ApplyDifficultyScaling(difficulty);
        if (waveActive)
        {
            waveEnemies.Add(enemy);
        }
    }
    // ---------------------------------------------------------
    // COMBAT TRACKING
    // ---------------------------------------------------------
    private void HandleEnemyDeath(EnemyBase enemy)
    {
        if (enemy == ActiveBoss)
        {
            ActiveBoss = null;
            return;
        }

        if (GameDirector.Instance?.IsRunFinished == true) return;

        RegularKills++;
        StatisticsManager.Instance?.IncrementStat("KILLS_REGULAR");
        if (waveEnemies.Remove(enemy)) TryFinishWave();
    }

    private void TryFinishWave()
    {
        if (!waveActive || spawningWave || waveEnemies.Count > 0) return;

        if (!tookDamageThisWave)
            StatisticsManager.Instance?.IncrementStat("PERFECT_WAVES");

        waveActive = false;
        tookDamageThisWave = false;
        CurrentWave++;
        OnWaveFinished?.Invoke(CurrentWave);
    }

    public void TookDamageThisWave()
    {
        tookDamageThisWave = true;
    }

#if UNITY_EDITOR
    internal bool CanClearWaveForPortalTest => PortalTestMode.IsActive && waveActive &&
        !clearingWaveForTest && ActiveBoss == null && Time.timeScale > 0f;

    internal void ClearWaveForPortalTest()
    {
        if (!CanClearWaveForPortalTest) return;

        StopAllCoroutines();
        clearingWaveForTest = true;
        spawningWave = true;
        StartCoroutine(DefeatCurrentWaveForTest());
    }

    private IEnumerator DefeatCurrentWaveForTest()
    {
        // Let enemies from the current frame finish their Start callbacks.
        yield return null;
        foreach (EnemyBase enemy in FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))
        {
            if (enemy == null || enemy is BossBase) continue;

            // Each earned level-up gets its own choice before the next kill.
            if (Time.timeScale <= 0f) yield return new WaitUntil(() => Time.timeScale > 0f);
            if (enemy != null) enemy.DefeatForPortalTest();
            if (!waveActive) yield break;
        }

        waveEnemies.Clear();
        spawningWave = false;
        clearingWaveForTest = false;
        TryFinishWave();
    }
#endif

    public void ResetCombatTracking()
    {
        StopAllCoroutines();
        waveEnemies.Clear();
        waveActive = false;
        spawningWave = false;
#if UNITY_EDITOR
        clearingWaveForTest = false;
#endif
        tookDamageThisWave = false;
        ActiveBoss = null;
    }

    private int CalculateWaveEnemyCount(float difficultyMultiplier)
    {
        float difficultyOverBase = Mathf.Max(0f, difficultyMultiplier - 1f);
        int bonusCount = Mathf.FloorToInt(difficultyOverBase / Mathf.Max(0.01f, extraEnemyEveryDifficulty));
        return Mathf.Max(1, baseEnemiesPerWave + bonusCount);
    }
}
