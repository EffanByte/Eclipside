using UnityEngine;

[System.Serializable]
public class SylvaraTierPreset
{
    public float vineLanceCooldown = 3.2f;
    public float pondCooldown = 14f;
    public int webSpawnCount = 2;
    public int doubleLineEveryNthCast = 0;
}

[System.Serializable]
public class ObsidianWardenTierPreset
{
    public float slamCooldown = 8.5f;
    public int spikeCount = 8;
    public float spikeDuration = 3.5f;
    public int delayedBloomSpikes = 0;
    public float delayedBloomDelay = 1.2f;
    public float backArcPulseTriggerTime = 1.2f;
    public float backArcPulseCooldown = 6.0f;
    public float facingLockSeconds = 0.4f;
}

[System.Serializable]
public class VelKariTierPreset
{
    public float mirageCooldown = 18f;
    public int mirageCount = 2;
    public float mirageDamageMultiplier = 0.60f;
    public float shatterCooldown = 9.5f;
    public float shatterOuterRadiusTiles = 6.5f;
    public float graspCooldown = 12f;
}

[CreateAssetMenu(fileName = "ChaosResidueConfig", menuName = "Eclipside/Chaos Residue Config")]
public class ChaosResidueConfig : ScriptableObject
{
    [Header("Portal Offer")]
    [Range(0f, 1f)] public float siphonRate = 0.20f;
    public int bossTierCapDelta = 1;

    [Header("Tiers (CR bands)")]
    public int[] tierMaxCr = { 19, 39, 59, 79, 100 };

    [Header("Portal Rewards")]
    public float[] rupeeMultByTier = { 1.00f, 1.15f, 1.35f, 1.60f, 1.90f };
    public int[] mythicChestChanceByTier = { 5, 7, 9, 12, 15 };
    public int mythicChestKeysRequired = 3;
    [Range(0f, 1f)] public float rupeePayoutMin = 0.25f;
    [Range(0f, 1f)] public float rupeePayoutMax = 0.35f;

    [Header("Segment Soft Caps (Normal / Quick)")]
    public int[] normalSoftCaps = { 25, 40, 55, 70, 85, 100 };
    public int[] quickSoftCaps = { 40, 70, 100 };

    [Header("Chaos-Infused Level Ups")]
    [Range(0f, 1f)] public float chaosOfferChanceQuick = 0.25f;
    [Range(0f, 1f)] public float chaosOfferChanceNormal = 0.18f;
    public int chaosPityQuick = 4;
    public int chaosPityNormal = 5;
    public int chaosCrMinQuick = 8;
    public int chaosCrMaxQuick = 14;
    public int chaosCrMinNormal = 5;
    public int chaosCrMaxNormal = 9;
    public float overchargeMultiplier = 1.15f;

    [Header("Permanent Item CR (min, max)")]
    public Vector2Int itemCrRareNormal = new Vector2Int(6, 10);
    public Vector2Int itemCrEpicNormal = new Vector2Int(12, 18);
    public Vector2Int itemCrMythicNormal = new Vector2Int(18, 26);
    public Vector2Int itemCrRareQuick = new Vector2Int(9, 14);
    public Vector2Int itemCrEpicQuick = new Vector2Int(16, 24);
    public Vector2Int itemCrMythicQuick = new Vector2Int(22, 32);

    [Header("Boss Presets — Sylvara (T0..T4)")]
    public SylvaraTierPreset[] sylvaraTierPresets = new SylvaraTierPreset[]
    {
        new SylvaraTierPreset { vineLanceCooldown = 3.2f, pondCooldown = 14f, webSpawnCount = 2, doubleLineEveryNthCast = 0 },
        new SylvaraTierPreset { vineLanceCooldown = 3.0f, pondCooldown = 13f, webSpawnCount = 2, doubleLineEveryNthCast = 0 },
        new SylvaraTierPreset { vineLanceCooldown = 2.8f, pondCooldown = 12f, webSpawnCount = 2, doubleLineEveryNthCast = 0 },
        new SylvaraTierPreset { vineLanceCooldown = 2.8f, pondCooldown = 12f, webSpawnCount = 2, doubleLineEveryNthCast = 3 },
        new SylvaraTierPreset { vineLanceCooldown = 2.8f, pondCooldown = 12f, webSpawnCount = 3, doubleLineEveryNthCast = 2 },
    };

    [Header("Boss Presets — Obsidian Warden (T0..T4)")]
    public ObsidianWardenTierPreset[] obsidianWardenTierPresets = new ObsidianWardenTierPreset[]
    {
        new ObsidianWardenTierPreset { slamCooldown = 8.5f, spikeCount = 8, spikeDuration = 3.5f, delayedBloomSpikes = 0, delayedBloomDelay = 1.2f, backArcPulseTriggerTime = 1.2f, backArcPulseCooldown = 6.0f, facingLockSeconds = 0.4f },
        new ObsidianWardenTierPreset { slamCooldown = 7.8f, spikeCount = 8, spikeDuration = 3.8f, delayedBloomSpikes = 0, delayedBloomDelay = 1.2f, backArcPulseTriggerTime = 1.2f, backArcPulseCooldown = 5.7f, facingLockSeconds = 0.45f },
        new ObsidianWardenTierPreset { slamCooldown = 7.2f, spikeCount = 10, spikeDuration = 4.2f, delayedBloomSpikes = 0, delayedBloomDelay = 1.2f, backArcPulseTriggerTime = 1.05f, backArcPulseCooldown = 5.4f, facingLockSeconds = 0.5f },
        new ObsidianWardenTierPreset { slamCooldown = 7.2f, spikeCount = 10, spikeDuration = 4.2f, delayedBloomSpikes = 2, delayedBloomDelay = 1.2f, backArcPulseTriggerTime = 1.05f, backArcPulseCooldown = 5.4f, facingLockSeconds = 0.5f },
        new ObsidianWardenTierPreset { slamCooldown = 6.6f, spikeCount = 12, spikeDuration = 4.6f, delayedBloomSpikes = 2, delayedBloomDelay = 1.0f, backArcPulseTriggerTime = 0.9f, backArcPulseCooldown = 5.0f, facingLockSeconds = 0.6f },
    };

    public SylvaraTierPreset GetSylvaraPreset(int tier)
    {
        if (sylvaraTierPresets == null || sylvaraTierPresets.Length == 0)
        {
            return new SylvaraTierPreset();
        }

        return sylvaraTierPresets[Mathf.Clamp(tier, 0, sylvaraTierPresets.Length - 1)];
    }

    public ObsidianWardenTierPreset GetObsidianWardenPreset(int tier)
    {
        if (obsidianWardenTierPresets == null || obsidianWardenTierPresets.Length == 0)
        {
            return new ObsidianWardenTierPreset();
        }

        return obsidianWardenTierPresets[Mathf.Clamp(tier, 0, obsidianWardenTierPresets.Length - 1)];
    }

    [Header("Boss Presets — Vel'Kari (T0..T4)")]
    public VelKariTierPreset[] velKariTierPresets =
    {
        new VelKariTierPreset(),
        new VelKariTierPreset { mirageCooldown = 16.5f, shatterCooldown = 8.8f, graspCooldown = 11f },
        new VelKariTierPreset { mirageCooldown = 15f, mirageDamageMultiplier = 0.65f, shatterCooldown = 8.2f, graspCooldown = 10.5f },
        new VelKariTierPreset { mirageCooldown = 15f, mirageCount = 3, mirageDamageMultiplier = 0.65f, shatterCooldown = 7.8f, graspCooldown = 10.5f },
        new VelKariTierPreset { mirageCooldown = 13.5f, mirageCount = 3, mirageDamageMultiplier = 0.65f, shatterCooldown = 7.2f, shatterOuterRadiusTiles = 7f, graspCooldown = 9.8f },
    };

    public VelKariTierPreset GetVelKariPreset(int tier)
    {
        if (velKariTierPresets == null || velKariTierPresets.Length == 0)
        {
            return new VelKariTierPreset();
        }

        return velKariTierPresets[Mathf.Clamp(tier, 0, velKariTierPresets.Length - 1)] ?? new VelKariTierPreset();
    }

    public int TierFrom(int cr)
    {
        cr = Mathf.Clamp(cr, 0, 100);
        for (int i = 0; i < tierMaxCr.Length; i++)
        {
            if (cr <= tierMaxCr[i])
            {
                return i;
            }
        }

        return tierMaxCr.Length - 1;
    }

    public int MaxCrForTier(int tier)
    {
        if (tierMaxCr == null || tierMaxCr.Length == 0)
        {
            return 100;
        }

        tier = Mathf.Clamp(tier, 0, tierMaxCr.Length - 1);
        return tierMaxCr[tier];
    }

    public int SoftCapForPortal(int portalNumber, bool quickRun)
    {
        int[] caps = quickRun ? quickSoftCaps : normalSoftCaps;
        if (caps == null || caps.Length == 0)
        {
            return 100;
        }

        int index = Mathf.Clamp(portalNumber - 1, 0, caps.Length - 1);
        return caps[index];
    }

    public float RupeeMultForTier(int tier)
    {
        if (rupeeMultByTier == null || rupeeMultByTier.Length == 0)
        {
            return 1f;
        }

        return rupeeMultByTier[Mathf.Clamp(tier, 0, rupeeMultByTier.Length - 1)];
    }

    public int MythicChestChanceForTier(int tier)
    {
        if (mythicChestChanceByTier == null || mythicChestChanceByTier.Length == 0)
        {
            return 0;
        }

        return mythicChestChanceByTier[Mathf.Clamp(tier, 0, mythicChestChanceByTier.Length - 1)];
    }

    public static ChaosResidueConfig CreateDefault()
    {
        return CreateInstance<ChaosResidueConfig>();
    }
}
