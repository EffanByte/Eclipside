using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;

public class ChaosResidueManager : MonoBehaviour
{
    private static ChaosResidueManager instance;
    private ChaosResidueConfig config;
    private int levelUpsWithoutInfusion;
    private StatType? lastInfusedStat;

    [SerializeField] private ChaosResidueConfig configOverride;

    public event Action<int, int> OnCrChanged;
    public event Action<StatType, int> OnChaosLevelUpTaken;

    public int CurrentCr { get; private set; }
    public int OverflowDebt { get; private set; }
    public bool UseQuickRunCaps;

    internal int CurrentSoftCap => Config.SoftCapForPortal(
        GameDirector.Instance != null ? GameDirector.Instance.CurrentBiomeIndex + 1 : 1, UseQuickRunCaps);

    public static ChaosResidueManager Instance => EnsureExists();

    public ChaosResidueConfig Config
    {
        get
        {
            if (config == null)
            {
                config = configOverride != null ? configOverride : ChaosResidueConfig.CreateDefault();
            }

            return config;
        }
    }

    public static ChaosResidueManager EnsureExists()
    {
        if (instance != null)
        {
            return instance;
        }

        GameObject managerObject = new GameObject("ChaosResidueManager");
        instance = managerObject.AddComponent<ChaosResidueManager>();
        DontDestroyOnLoad(managerObject);
        return instance;
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
    }

    public void BeginRun()
    {
        CurrentCr = 0;
        OverflowDebt = 0;
        levelUpsWithoutInfusion = 0;
        lastInfusedStat = null;
        RaiseCrChanged();
    }

    internal bool TryRollInfusion(IReadOnlyList<StatType> candidates, out StatType stat, out int residue)
    {
        stat = default;
        residue = 0;
        float chance = UseQuickRunCaps ? Config.chaosOfferChanceQuick : Config.chaosOfferChanceNormal;
        int pity = UseQuickRunCaps ? Config.chaosPityQuick : Config.chaosPityNormal;
        if (levelUpsWithoutInfusion < pity && chance < 1f && Random.value >= chance)
        {
            levelUpsWithoutInfusion++;
            return false;
        }

        float totalWeight = 0f;
        foreach (StatType candidate in candidates)
        {
            if (candidate != lastInfusedStat) totalWeight += GetInfusionWeight(candidate);
        }

        if (totalWeight <= 0f)
        {
            levelUpsWithoutInfusion++;
            return false;
        }

        float roll = Random.Range(0f, totalWeight);
        foreach (StatType candidate in candidates)
        {
            if (candidate == lastInfusedStat) continue;
            stat = candidate;
            roll -= GetInfusionWeight(candidate);
            if (roll <= 0f) break;
        }

        int minimum = UseQuickRunCaps ? Config.chaosCrMinQuick : Config.chaosCrMinNormal;
        int maximum = UseQuickRunCaps ? Config.chaosCrMaxQuick : Config.chaosCrMaxNormal;
        residue = Random.Range(minimum, maximum + 1);
        lastInfusedStat = stat;
        levelUpsWithoutInfusion = 0;
        return true;
    }

    internal void TakeInfusedUpgrade(StatType stat, int residue)
    {
        GrantCr(residue);
        OnChaosLevelUpTaken?.Invoke(stat, residue);
    }

    internal void GrantPermanentItemResidue(ItemRarity rarity)
    {
        Vector2Int range = rarity switch
        {
            ItemRarity.Rare => UseQuickRunCaps ? Config.itemCrRareQuick : Config.itemCrRareNormal,
            ItemRarity.Epic => UseQuickRunCaps ? Config.itemCrEpicQuick : Config.itemCrEpicNormal,
            ItemRarity.Mythical => UseQuickRunCaps ? Config.itemCrMythicQuick : Config.itemCrMythicNormal,
            _ => Vector2Int.zero
        };

        if (range.y > 0)
        {
            GrantCr(Random.Range(range.x, range.y + 1));
        }
    }

    private static float GetInfusionWeight(StatType stat) => stat switch
    {
        StatType.AttackSpeed or StatType.Speed or StatType.CritChance => 0.85f,
        StatType.MaxHealth or StatType.Defense => 0.75f,
        _ => 1f
    };

    public void GrantCr(int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        int softCap = CurrentSoftCap;
        int newTotal = CurrentCr + amount;

        if (newTotal > softCap)
        {
            OverflowDebt += newTotal - softCap;
            CurrentCr = softCap;
        }
        else
        {
            CurrentCr = newTotal;
        }

        Debug.Log($"<color=#e04343>[ChaosResidue] +{amount} CR -> {CurrentCr} CR (soft cap {softCap}, debt {OverflowDebt})</color>");
        RaiseCrChanged();
    }

    public void DevGrantCr(int amount)
    {
        CurrentCr = Mathf.Clamp(CurrentCr + amount, 0, 100);
        Debug.Log($"<color=#e04343>[ChaosResidue] Dev grant +{amount} -> {CurrentCr} CR</color>");
        RaiseCrChanged();
    }

    public void SpendForBoss()
    {
        CurrentCr = 0;
        OverflowDebt = 0;
        RaiseCrChanged();
    }

    private void RaiseCrChanged()
    {
        OnCrChanged?.Invoke(CurrentCr, OverflowDebt);
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    private void Update()
    {
        if (Keyboard.current?.rKey.wasPressedThisFrame == true &&
            GameDirector.Instance != null && RunSceneTransitionState.HasActiveRun && Time.timeScale > 0f)
        {
            DevGrantCr(10);
        }
    }
#endif
}
