using UnityEngine;
using System.Collections.Generic;
using System;

public class StatisticsManager : MonoBehaviour
{
    public static StatisticsManager Instance { get; private set; }

    // Runtime storage (Fast lookup for achievements)
    private Dictionary<string, int> stats = new Dictionary<string, int>();
    
    public event Action<string, int, int> OnStatChanged; 
    private const string FILE_NAME = "Save_Stats";
    private bool hasDiedThisRun = false;
    private bool tookDamageThisRun = false; // For "Flawless" achievements

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        LoadStats();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void IncrementStat(string key, int amount = 1)
    {
        if (!stats.ContainsKey(key)) stats[key] = 0;
        
        stats[key] += amount;
        if (key == "TOTAL_DEATHS" && amount > 0) hasDiedThisRun = true;
        
        // Fire ONE event containing ALL info
        OnStatChanged?.Invoke(key, stats[key], amount);
        
        SaveStats(); 
    }

    // ---------------------------------------------------------
    // MAPPING LOGIC (Save File <-> Dictionary)
    // ---------------------------------------------------------

    private void LoadStats()
    {
        SaveFile_Stats data = SaveManager.Load<SaveFile_Stats>(FILE_NAME);

        
        stats["TOTAL_RUNS"] = data.stats.total_runs_started;
        stats["RUNS_COMPLETED"] = data.stats.total_runs_completed;
        stats["TOTAL_DEATHS"] = data.stats.total_deaths;
        
        // Combat
        stats["KILLS_REGULAR"] = data.stats.enemies_killed.regular;
        stats["KILLS_BOSS"] = data.stats.enemies_killed.bosses;
        stats["KILLS_MINIBOSS"] = data.stats.enemies_killed.mini_bosses;
        stats["KILLS_SYNERGY"] = data.stats.gameplay.synergy_kills;
        stats["KILLS_STATUS"] = data.stats.gameplay.status_kills;

        // Economy
        stats["CHESTS_OPENED"] = data.stats.economy.chests_opened;
        stats["RUPEE_SPENT"] = data.stats.economy.rupee_spent_in_shops;
        stats["ITEMS_PURCHASED"] = data.stats.economy.items_purchased;

        // Gameplay
        stats["ARENA_WAVE"] = data.stats.gameplay.highest_arena_wave;
        stats["PERFECT_WAVES"] = data.stats.gameplay.perfect_waves;
        stats["PORTALS_OPENED"] = data.stats.gameplay.portals_opened;
        stats["RUN_TIME"] = data.stats.gameplay.run_time;
    }

    private void SaveStats()
    {
        // 1. Load current state (to preserve achievements/challenges)
        SaveFile_Stats data = SaveManager.Load<SaveFile_Stats>(FILE_NAME);

        // 2. Write Dictionary values back to specific fields
        if (stats.ContainsKey("TOTAL_RUNS")) data.stats.total_runs_started = stats["TOTAL_RUNS"];
        if (stats.ContainsKey("RUNS_COMPLETED")) data.stats.total_runs_completed = stats["RUNS_COMPLETED"];
        if (stats.ContainsKey("TOTAL_DEATHS")) data.stats.total_deaths = stats["TOTAL_DEATHS"];
        
        if (stats.ContainsKey("KILLS_REGULAR")) data.stats.enemies_killed.regular = stats["KILLS_REGULAR"];
        if (stats.ContainsKey("KILLS_BOSS")) data.stats.enemies_killed.bosses = stats["KILLS_BOSS"];
        if (stats.ContainsKey("KILLS_MINIBOSS")) data.stats.enemies_killed.mini_bosses = stats["KILLS_MINIBOSS"];
        
        if (stats.ContainsKey("CHESTS_OPENED")) data.stats.economy.chests_opened = stats["CHESTS_OPENED"];
        if (stats.ContainsKey("RUPEE_SPENT")) data.stats.economy.rupee_spent_in_shops = stats["RUPEE_SPENT"];
        if (stats.ContainsKey("PERFECT_WAVES")) data.stats.gameplay.perfect_waves = stats["PERFECT_WAVES"];
        if (stats.ContainsKey("PORTALS_OPENED")) data.stats.gameplay.portals_opened = stats["PORTALS_OPENED"];
        // 3. Save
        SaveManager.Save(FILE_NAME, data);
    }

        public void ResetRunSession()
    {
        hasDiedThisRun = false;
        tookDamageThisRun = false;
    }

    public bool HasDiedThisRun() => hasDiedThisRun; 
    public int GetStat(string key)
    {
        if (stats.ContainsKey(key))
            return stats[key];
        return 0;
    }
}
