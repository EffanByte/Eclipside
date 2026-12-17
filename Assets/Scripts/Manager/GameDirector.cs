using UnityEngine;
using System;
using System.Collections.Generic;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using Random = UnityEngine.Random;
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine.InputSystem;
#endif
public class GameDirector : MonoBehaviour
{
    public static GameDirector Instance { get; private set; }

    [Header("Campaign Settings")]
    [SerializeField] private List<BiomeData> campaignBiomes;
    [SerializeField] private List<BiomeData> quickCampaignBiomes;
    private int currentBiomeIndex = 0;

    [Header("Progression Settings")]
    [SerializeField] private float timeBetweenWaves = 30f;
    [SerializeField] private float difficultyScaling = 0.1f; 
    [SerializeField] private float difficultyCurveWeight = 0.05f;
    [SerializeField] private int maxWaveCount = 10; // Will be overridden by BiomeData

    [Header("Progression Objects")]
    [Tooltip("The Portal prefab that spawns when the biome loads")]
    [SerializeField] private GameObject biomePortalPrefab;
    [Tooltip("Possible portal offsets from the run entry point, in world units.")]
    [SerializeField] private Vector2[] portalSpawnOffsets =
    {
        new Vector2(0f, 3f), new Vector2(2.1f, 3f), new Vector2(3.9f, 1.2f), new Vector2(4.2f, -1.2f),
        new Vector2(3.3f, -3f), new Vector2(1.2f, -4.2f), new Vector2(-.9f, -3.9f), new Vector2(-3.3f, -3f),
        new Vector2(-3.9f, -1.5f), new Vector2(-3.9f, 1.2f), new Vector2(-3f, 3f), new Vector2(-1.2f, 4.2f),
        new Vector2(1.5f, 4.2f), new Vector2(0f, -2.7f), new Vector2(3f, -.3f), new Vector2(-2.7f, .3f),
    };

    [Header("Generation & Rewards")]
    [SerializeField] private GameObject timedChestPrefab;
    [SerializeField] private float chestSpawnRadius = 5f;
    [SerializeField] private GameObject mythicChestPrefab;

    [Header("Boss Health Bar")]
    [SerializeField] private Sprite bossHealthFillSprite;
    [SerializeField] private Sprite bossHealthFrameSprite;
    [SerializeField] private Sprite bossHealthBackgroundSprite;
    
    // Events
    public event Action<bool> OnCombatStateChanged; 
    public event Action OnWaveAdvanced; 
    public event Action OnLevelCompleted;
    public event Action OnRunCompleted;

    // State
    public bool IsWaveActive { get; private set; } = false;
    public bool IsPaused { get; private set; } = false;
    public bool IsRunFinished { get; private set; }
    public int CurrentBiomeIndex => currentBiomeIndex;
    internal int RunBiomeCount => campaignBiomes.Count;
    public float CurrentDifficultyValue => currentDifficultyVal;
    
    private float currentTimerValue; 
    public float currentDifficultyVal = 1.0f;
    
    private WaveManager waveManager;
    private Transform playerTransform;
    private Vector3 runEntryPosition;
    private Vector3? lastPortalPosition;
    private readonly HashSet<Vector2> usedPortalOffsets = new HashSet<Vector2>();
    private static readonly Dictionary<BiomeData, Vector3> PreviousPortalPositions = new Dictionary<BiomeData, Vector3>();
    private BiomePortal activePortal;
    private bool bossEncounterTriggered;
    private bool bossDefeatedForBiome;
    private bool portalOfferPending;
    private PortalOfferResult lastPortalOffer;
    private PortalFightBarrier activeFightBarrier;
    private int biomesCleared;
    private int residueOffered;
    private readonly Dictionary<Tilemap, Color> baseTilemapColors = new Dictionary<Tilemap, Color>();

    public PortalOfferResult LastPortalOffer => lastPortalOffer;

#if UNITY_EDITOR
    private const string BossHealthBarPath = "Assets/UI/healthbar.png";
    private const string BossHealthBarFramePath = "Assets/UI/healthbar_dragon_frame.png";
#endif

    private void Awake()
    {
        Instance = this;
        waveManager = gameObject.AddComponent<WaveManager>();

        if (GetComponent<SceneBoundaryWalls>() == null)
        {
            gameObject.AddComponent<SceneBoundaryWalls>();
        }

        BossHealthBarUI bossHealthBarUi = GetComponent<BossHealthBarUI>();
        if (bossHealthBarUi == null)
        {
            bossHealthBarUi = gameObject.AddComponent<BossHealthBarUI>();
        }

        bossHealthBarUi.Configure(bossHealthFillSprite, bossHealthFrameSprite, bossHealthBackgroundSprite);
    }

    private void Start()
    {
        Time.timeScale = 1f;

        if (ChallengeManager.Instance != null)
        {
            ChallengeManager.Instance.ApplyActiveChallenges();
        }

        PlayerController.Instance.OnPlayerDeath += HandlePlayerDefeated;
        waveManager.OnWaveFinished += WaveFinishedRoutine;
        BossBase.OnBossDefeated += HandleBossDefeated;
        OnWaveAdvanced += TriggerWave;

        if (!RunSceneTransitionState.HasActiveRun)
        {
            RunMode mode = RunMode.Normal;
#if UNITY_EDITOR
            if (PlayModeRunLength.IsQuick) mode = RunMode.Quick;
#endif
            RunSceneTransitionState.BeginNewRun(mode);
        }

        bool quickRun = RunSceneTransitionState.Mode == RunMode.Quick;
        if (quickRun) campaignBiomes = quickCampaignBiomes;

        if (campaignBiomes == null || campaignBiomes.Count == 0)
        {
            Debug.LogError($"No biomes assigned for {RunSceneTransitionState.Mode} runs.");
            return;
        }

        ChaosResidueManager chaos = ChaosResidueManager.Instance;
        chaos.UseQuickRunCaps = quickRun;
        chaos.BeginRun();

        StatisticsManager.Instance?.ResetRunSession();
        StatisticsManager.Instance?.IncrementStat("TOTAL_RUNS");
        runEntryPosition = PlayerController.Instance.transform.position;

        currentTimerValue = RunSceneTransitionState.CurrentRunTimeSeconds;
        currentDifficultyVal = CalculateDifficultyFromTime(currentTimerValue);
        LoadBiome(RunSceneTransitionState.CurrentBiomeIndex);

#if UNITY_EDITOR
        if (PortalTestMode.IsActive)
        {
            PortalTestControls.Create(this, waveManager);
            ChaosMessageToast.Show("Portal Test Mode. R adds 10 CR. K defeats the active guardian.");
        }
#endif
    }

    private void Update()
    {
        if (IsPaused || IsRunFinished || RunSceneTransitionState.IsChangingScene)
        {
            return;
        }

#if UNITY_EDITOR
        if (PortalTestMode.IsActive && Time.timeScale > 0f && Keyboard.current?.kKey.wasPressedThisFrame == true)
        {
            waveManager.ActiveBoss?.DefeatForPortalTest();
        }
#endif

        currentTimerValue += Time.deltaTime;
        currentDifficultyVal = CalculateDifficultyFromTime(currentTimerValue);

        if (RunSceneTransitionState.HasActiveRun)
        {
            RunSceneTransitionState.SetBiomeState(currentBiomeIndex, currentDifficultyVal, currentTimerValue);
        }
    }

    private void OnDestroy()
    {
        if (PlayerController.Instance != null)
        {
            PlayerController.Instance.OnPlayerDeath -= HandlePlayerDefeated;
        }

        if (waveManager != null)
        {
            waveManager.OnWaveFinished -= WaveFinishedRoutine;
        }

        BossBase.OnBossDefeated -= HandleBossDefeated;
        OnWaveAdvanced -= TriggerWave;

        if (Instance == this)
        {
            Instance = null;
        }
    }

    // ---------------------------------------------------------
    // BIOME LOGIC
    // ---------------------------------------------------------
    private void LoadBiome(int index)
    {
        if (index >= campaignBiomes.Count)
        {
            Debug.Log("YOU WON THE GAME! All Biomes Cleared.");
            CompleteRun(true);
            return;
        }

        currentBiomeIndex = index;
        BiomeData currentBiome = campaignBiomes[index];
        RunSceneTransitionState.SetBiomeState(currentBiomeIndex, currentDifficultyVal, currentTimerValue);
        maxWaveCount = Mathf.Max(1, currentBiome.wavesToClear);
        bossEncounterTriggered = false;
        bossDefeatedForBiome = false;
        portalOfferPending = false;
        PlayerController player = PlayerController.Instance;
        playerTransform = player != null ? player.transform : null;

        PrepareSceneForBiomeLoad();
        if (player != null && !player.IsDead) player.RestoreFullHealth();
        ApplyBiomeTileTint(currentBiome);
        ChaosResidueHudMeter.RefreshForBiome(ChaosResidueManager.Instance);

        Debug.Log($"=== ENTERING BIOME: {currentBiome.GetDisplayName()} ===");
        BiomeTitleOverlay.Show(currentBiome);

        // Tell WaveManager what enemies to use
        waveManager.InitializeBiome(currentBiome);

        ZoneSpawner.SpawnZones();

        SpawnChests();
        SpawnBiomePortal(currentBiome);
        TriggerWave();
    }

    // ---------------------------------------------------------
    // THE GAME LOOP
    // ---------------------------------------------------------


    private void TriggerWave()
    {
        waveManager.TriggerWave(currentDifficultyVal);
    }

    // ---------------------------------------------------------
    // CALLBACKS (Called by WaveManager)
    // ---------------------------------------------------------

    public void NotifyWaveStarted()
    {
        IsWaveActive = true;
        OnCombatStateChanged?.Invoke(true);
    }


    public void WaveFinishedRoutine(int waveCount)
    {
        IsWaveActive = false;
        OnCombatStateChanged?.Invoke(false);

        if (IsRunFinished || bossEncounterTriggered)
        {
            return;
        }

        if (waveCount > maxWaveCount)
        {
            Debug.Log($"All waves cleared in {campaignBiomes[currentBiomeIndex].biomeName}. Interact with the portal to challenge the guardian.");
            ChaosMessageToast.Show(L("portal.waves_cleared", "Waves cleared. Interact with the portal to challenge the guardian."));
        }
        else
        {
            OnWaveAdvanced?.Invoke();
        }
    }

    private void SpawnBiomePortal(BiomeData biome)
    {
        if (activePortal != null)
        {
            Destroy(activePortal.gameObject);
            activePortal = null;
        }

        if (biomePortalPrefab != null && playerTransform != null)
        {
            GameObject portalObj = Instantiate(biomePortalPrefab, ChoosePortalPosition(biome), Quaternion.identity);
            activePortal = portalObj.GetComponent<BiomePortal>();
        }
        else
        {
            Debug.LogWarning("No Portal Prefab assigned.");
        }
    }

    private Vector3 ChoosePortalPosition(BiomeData biome)
    {
        Vector3 fixedPosition = runEntryPosition + Vector3.up * 3f;
        if (PortalTestMode.IsActive || portalSpawnOffsets == null || portalSpawnOffsets.Length == 0)
        {
            return fixedPosition;
        }

        Physics2D.SyncTransforms();
        int obstructionMask = ~LayerMask.GetMask("Player", "Enemy", "EnemyDamage", "UI", "Ignore Raycast");
        bool hasPreviousBiomePosition = PreviousPortalPositions.TryGetValue(biome, out Vector3 previousBiomePosition);
        var fresh = new List<Vector2>();
        var reused = new List<Vector2>();

        foreach (Vector2 offset in portalSpawnOffsets)
        {
            Vector3 position = runEntryPosition + (Vector3)offset;
            if (Vector2.Distance(position, playerTransform.position) < 1.5f ||
                (lastPortalPosition.HasValue && Vector2.Distance(position, lastPortalPosition.Value) < .5f) ||
                (hasPreviousBiomePosition && Vector2.Distance(position, previousBiomePosition) < .5f))
            {
                continue;
            }

            bool blocked = false;
            foreach (Collider2D hit in Physics2D.OverlapCircleAll(position, .6f, obstructionMask))
            {
                if (!hit.isTrigger || hit.GetComponentInParent<IInteractable>() != null)
                {
                    blocked = true;
                    break;
                }
            }

            if (blocked) continue;
            (usedPortalOffsets.Contains(offset) ? reused : fresh).Add(offset);
        }

        List<Vector2> available = fresh.Count > 0 ? fresh : reused;
        if (available.Count == 0) return fixedPosition;

        Vector2 chosen = available[Random.Range(0, available.Count)];
        usedPortalOffsets.Add(chosen);
        Vector3 spawn = runEntryPosition + (Vector3)chosen;
        lastPortalPosition = spawn;
        PreviousPortalPositions[biome] = spawn;
        return spawn;
    }

    public void HandlePortalInteraction()
    {
        if (IsRunFinished || portalOfferPending || bossEncounterTriggered ||
            FindFirstObjectByType<WraithboundMimic>() != null)
        {
            return;
        }

        if (bossDefeatedForBiome)
        {
            AdvanceToNextBiome();
            return;
        }

        if (waveManager.CurrentWave <= maxWaveCount)
        {
            ChaosMessageToast.Show(L("portal.waves_required", "Clear the remaining waves to challenge the guardian."));
            return;
        }

        if (!waveManager.HasBossAvailable())
        {
            Debug.LogError($"No guardian configured for {campaignBiomes[currentBiomeIndex].biomeName}.");
            return;
        }

        portalOfferPending = true;
        PortalOfferUI.Show(OnPortalOfferConfirmed, OnPortalOfferCancelled);
    }

    private void OnPortalOfferConfirmed(OfferPercent offerPercent)
    {
        if (!portalOfferPending || IsRunFinished) return;

        portalOfferPending = false;

        ChaosResidueManager chaos = ChaosResidueManager.Instance;
        lastPortalOffer = PortalOfferMath.Resolve(chaos.CurrentCr, chaos.OverflowDebt, offerPercent, chaos.Config);
        residueOffered += lastPortalOffer.rewardCr;
        chaos.SpendForBoss();

        Debug.Log($"<color=cyan>[PortalOffer] {lastPortalOffer.offerPercent}: RewardCR {lastPortalOffer.rewardCr} (T{lastPortalOffer.rewardTier}) · Siphon {lastPortalOffer.siphonCr} · Debt {lastPortalOffer.overflowDebtApplied} · GuardianPower {lastPortalOffer.bossPowerCr} (T{lastPortalOffer.bossTier})</color>");
        StartBossEncounterWithOffer(lastPortalOffer);
    }

    private void OnPortalOfferCancelled()
    {
        portalOfferPending = false;
    }

    private void StartBossEncounterWithOffer(PortalOfferResult offer)
    {
        Debug.Log($"Summoning biome boss for {campaignBiomes[currentBiomeIndex].biomeName}.");
        bossEncounterTriggered = true;
        ClearActiveEnemies();
        waveManager.ResetCombatTracking();

        Vector3 barrierCenter = activePortal != null
            ? activePortal.transform.position
            : (PlayerController.Instance != null ? PlayerController.Instance.transform.position : Vector3.zero);
        activeFightBarrier = PortalFightBarrier.Activate(barrierCenter,
            emberFrames: activePortal != null ? activePortal.CombatEmberFrames : null);

        Vector2 awayFromPlayer = (Vector2)(barrierCenter - playerTransform.position);
        if (awayFromPlayer.sqrMagnitude < 0.01f) awayFromPlayer = Vector2.up;
        Vector3 bossSpawn = barrierCenter + (Vector3)(awayFromPlayer.normalized * 2.4f);
        waveManager.StartBossEncounter(currentDifficultyVal, offer, bossSpawn, activeFightBarrier);
    }

    public string GetPortalPrompt()
    {
        if (bossDefeatedForBiome)
        {
            return currentBiomeIndex + 1 == campaignBiomes.Count
                ? L("portal.finish_run", "Finish Run")
                : L("portal.enter", "Enter Portal");
        }

        if (bossEncounterTriggered)
        {
            return L("portal.boss_active", "Boss Active");
        }

        return waveManager.CurrentWave <= maxWaveCount
            ? L("portal.waves_required", "Clear the remaining waves to challenge the guardian.")
            : L("portal.challenge_boss", "Challenge Boss");
    }

    // Called by the BiomePortal.cs script when the player interacts with it
    public void AdvanceToNextBiome()
    {
        if (IsRunFinished || !bossDefeatedForBiome) return;

        int nextBiomeIndex = currentBiomeIndex + 1;

        if (nextBiomeIndex >= campaignBiomes.Count)
        {
            Debug.Log("VICTORY! All Biomes Cleared!");
            CompleteRun(true);
        }
        else
        {
            LoadBiome(nextBiomeIndex);
        }
    }

    private void SpawnChests(int count = 3)
    {
        if (timedChestPrefab == null) return;
        
        playerTransform = PlayerController.Instance.transform;

        for (int i = 0; i < count; i++)
        {
            Vector2 offset = Random.insideUnitCircle * chestSpawnRadius;
            GameObject chest = Instantiate(timedChestPrefab, runEntryPosition + (Vector3)offset, Quaternion.identity);
            
            TimedChest chestScript = chest.GetComponent<TimedChest>();
            if (chestScript != null) chestScript.Setup(1); 
        }
    }

    public void SetMaxWaveCount(int count) { maxWaveCount = count; }
    public int GetMaxWaveCount() { return maxWaveCount; }

    private void HandlePlayerDefeated() => CompleteRun(false);

    private void CompleteRun(bool victory)
    {
        if (IsRunFinished) return;

        IsRunFinished = true;
        IsWaveActive = false;
        RunSceneTransitionState.Clear();
        StopAllCoroutines();
        waveManager.ResetCombatTracking();
        ClearActiveEnemies();

        if (activeFightBarrier != null)
        {
            activeFightBarrier.Deactivate();
            activeFightBarrier = null;
        }

        portalOfferPending = false;
        ChaosResidueManager.Instance.SpendForBoss();
        Time.timeScale = 0f;

        // The GDD puts the baseline between 35 and 45 Gold per completed environment.
        int gold = biomesCleared * 40;
        if (gold > 0) CurrencyManager.AddCurrency(CurrencyType.Gold, gold);

        StatisticsManager.Instance?.IncrementStat(victory ? "RUNS_COMPLETED" : "TOTAL_DEATHS");
        RunResultUI.Show(victory, biomesCleared, campaignBiomes.Count, waveManager.RegularKills,
            residueOffered, currentTimerValue, gold);
        if (victory) OnRunCompleted?.Invoke();
    }

    public float GetTimer() => currentTimerValue;

    private void HandleBossDefeated(BossBase boss)
    {
        if (IsRunFinished || !bossEncounterTriggered || boss != waveManager.ActiveBoss)
        {
            return;
        }

        bossEncounterTriggered = false;
        biomesCleared++;
        if (boss is Nyxarion)
        {
            var progression = SaveManager.Profile.progression ??= new ProgressionData();
            var flags = progression.flags ??= new ProgressionFlags();
            if (!flags.has_defeated_final_boss)
            {
                flags.has_defeated_final_boss = true;
                SaveManager.SaveProfile();
            }
        }
        IsWaveActive = false;
        OnCombatStateChanged?.Invoke(false);
        OnLevelCompleted?.Invoke();

        if (activeFightBarrier != null)
        {
            activeFightBarrier.Deactivate();
            activeFightBarrier = null;
        }

        AwardPortalRewards();
        ClearActiveEnemies();
        bossDefeatedForBiome = true;
        if (activePortal != null) activePortal.ShowActivatedSprite();
        ChaosMessageToast.Show(currentBiomeIndex + 1 == campaignBiomes.Count
            ? L("portal.run_ready", "Interact with the portal to finish the run.")
            : L("portal.travel_ready", "Portal ready. Interact to travel to the next biome."));
        Debug.Log($"Boss defeated in {campaignBiomes[currentBiomeIndex].biomeName}. Portal ready.");
    }

    private void AwardPortalRewards()
    {
        BiomeData biome = campaignBiomes[currentBiomeIndex];
        ChaosResidueConfig config = ChaosResidueManager.Instance.Config;
        PortalOfferResult offer = lastPortalOffer;

        int baseline = biome != null && biome.rupeeYieldBaseline > 0 ? biome.rupeeYieldBaseline : 25;
        float payout = baseline * Random.Range(config.rupeePayoutMin, config.rupeePayoutMax) * config.RupeeMultForTier(offer.rewardTier);
        int rupees = Mathf.RoundToInt(payout);

        if (rupees > 0 && PlayerController.Instance != null)
        {
            PlayerController.Instance.AddCurrency(CurrencyType.Rupee, rupees);
        }

        if (StatisticsManager.Instance != null)
        {
            StatisticsManager.Instance.IncrementStat("KILLS_MINIBOSS");
            StatisticsManager.Instance.IncrementStat("PORTALS_OPENED");
        }

        Debug.Log($"<color=cyan>[PortalOffer] RewardTier T{offer.rewardTier}: +{rupees} rupees (baseline {baseline}, x{config.RupeeMultForTier(offer.rewardTier):0.00}).</color>");

        TrySpawnMythicChest(config, offer);
    }

    private void TrySpawnMythicChest(ChaosResidueConfig config, PortalOfferResult offer)
    {
        int keysOwned = PlayerController.Instance != null ? PlayerController.Instance.keys : 0;
        int keysRequired = config.mythicChestKeysRequired;

        if (keysOwned < keysRequired)
        {
            ChaosMessageToast.Show(L("portal.chest.need_keys", "Need {0} Keys to enable the Mythic Chest chance.", keysRequired));
            return;
        }

        int chance = config.MythicChestChanceForTier(offer.rewardTier);
        if (Random.Range(0, 100) >= chance)
        {
            Debug.Log($"[PortalOffer] Mythic Chest roll failed ({chance}% chance at T{offer.rewardTier}).");
            return;
        }

        if (mythicChestPrefab == null)
        {
            Debug.LogWarning("[PortalOffer] Mythic Chest roll succeeded but no prefab is assigned to GameDirector.");
            return;
        }

        Vector3 spawnPos = activePortal != null
            ? activePortal.transform.position + new Vector3(1.5f, 1.5f, 0f)
            : Vector3.zero;
        GameObject chest = Instantiate(mythicChestPrefab, spawnPos, Quaternion.identity);
        chest.GetComponent<MythicChest>()?.Setup(keysRequired);

        Debug.Log($"<color=yellow>[PortalOffer] Mythic Chest spawned! ({chance}% chance at T{offer.rewardTier})</color>");
    }

    private float CalculateDifficultyFromTime(float elapsedSeconds)
    {
        float elapsedSteps = Mathf.Max(0f, elapsedSeconds / Mathf.Max(1f, timeBetweenWaves));
        float linearRamp = elapsedSteps * difficultyScaling;
        float curveRamp = Mathf.Pow(elapsedSteps, 1.35f) * difficultyCurveWeight;
        return Mathf.Max(1f, 1f + linearRamp + curveRamp);
    }

    private bool TryLoadBiomeScene(BiomeData biome)
    {
        if (biome == null || string.IsNullOrWhiteSpace(biome.sceneName))
        {
            return false;
        }

        string activeSceneName = SceneManager.GetActiveScene().name;
        if (string.Equals(activeSceneName, biome.sceneName, StringComparison.Ordinal))
        {
            return false;
        }

        Debug.Log($"[GameDirector] Loading biome scene '{biome.sceneName}' for '{biome.biomeName}'.");
        SceneManager.LoadScene(biome.sceneName);
        return true;
    }

    private void ApplyBiomeTileTint(BiomeData biome)
    {
        if (biome == null)
        {
            return;
        }

        Tilemap[] tilemaps = FindObjectsByType<Tilemap>(FindObjectsSortMode.None);
        foreach (Tilemap tilemap in tilemaps)
        {
            if (tilemap == null)
            {
                continue;
            }

            if (!baseTilemapColors.ContainsKey(tilemap))
            {
                baseTilemapColors[tilemap] = tilemap.color;
            }

            Color baseColor = baseTilemapColors[tilemap];
            Color tint = biome.tileTint;
            tilemap.color = new Color(
                baseColor.r * tint.r,
                baseColor.g * tint.g,
                baseColor.b * tint.b,
                baseColor.a * tint.a);
        }
    }

    private void PrepareSceneForBiomeLoad()
    {
        StopAllCoroutines();

        if (activeFightBarrier != null)
        {
            activeFightBarrier.Deactivate();
            activeFightBarrier = null;
        }

        ZoneSpawner.ClearZones();
        waveManager.ResetCombatTracking();
        activePortal = null;

        ClearActiveEnemies();

        TimedChest[] chests = FindObjectsByType<TimedChest>(FindObjectsSortMode.None);
        foreach (TimedChest chest in chests)
        {
            if (chest != null)
            {
                Destroy(chest.gameObject);
            }
        }

        BiomePortal[] portals = FindObjectsByType<BiomePortal>(FindObjectsSortMode.None);
        foreach (BiomePortal portal in portals)
        {
            if (portal != null)
            {
                Destroy(portal.gameObject);
            }
        }
    }

    private void ClearActiveEnemies()
    {
        EnemyBase[] enemies = FindObjectsByType<EnemyBase>(FindObjectsSortMode.None);
        foreach (EnemyBase enemy in enemies)
        {
            if (enemy != null)
            {
                Destroy(enemy.gameObject);
            }
        }
    }

    private string L(string key, string fallback, params object[] args)
    {
        return LocalizationManager.GetString(LocalizationManager.DefaultTable, key, fallback, args);
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        ResolveBossHealthBarSprites();
    }

    private void ResolveBossHealthBarSprites()
    {
        if (bossHealthFillSprite == null || bossHealthBackgroundSprite == null)
        {
            UnityEngine.Object[] barAssets = AssetDatabase.LoadAllAssetsAtPath(BossHealthBarPath);
            for (int i = 0; i < barAssets.Length; i++)
            {
                Sprite sprite = barAssets[i] as Sprite;
                if (sprite == null)
                {
                    continue;
                }

                if (bossHealthFillSprite == null && string.Equals(sprite.name, "healthbar_3", StringComparison.Ordinal))
                {
                    bossHealthFillSprite = sprite;
                }
                else if (bossHealthBackgroundSprite == null && string.Equals(sprite.name, "healthbar_0", StringComparison.Ordinal))
                {
                    bossHealthBackgroundSprite = sprite;
                }
            }
        }

        if (bossHealthFrameSprite == null)
        {
            UnityEngine.Object[] frameAssets = AssetDatabase.LoadAllAssetsAtPath(BossHealthBarFramePath);
            for (int i = 0; i < frameAssets.Length; i++)
            {
                Sprite sprite = frameAssets[i] as Sprite;
                if (sprite != null && string.Equals(sprite.name, "healthbar_dragon_frame_0", StringComparison.Ordinal))
                {
                    bossHealthFrameSprite = sprite;
                    break;
                }
            }
        }
    }
#endif
}
