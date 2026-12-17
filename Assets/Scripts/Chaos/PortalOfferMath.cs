using UnityEngine;

public enum OfferPercent
{
    P25 = 25,
    P60 = 60,
    P100 = 100
}

public struct PortalOfferResult
{
    public int totalCr;
    public int rewardCr;
    public int siphonCr;
    public int overflowDebtApplied;
    public int bossPowerCr;
    public int rewardTier;
    public int bossTier;
    public OfferPercent offerPercent;
}

public static class PortalOfferMath
{
    public static PortalOfferResult Resolve(int totalCr, int overflowDebt, OfferPercent offerPercent, ChaosResidueConfig config)
    {
        if (config == null)
        {
            config = ChaosResidueConfig.CreateDefault();
        }

        totalCr = Mathf.Clamp(totalCr, 0, 100);
        overflowDebt = Mathf.Max(0, overflowDebt);

        int rewardCr = Mathf.RoundToInt(totalCr * ((int)offerPercent) / 100f);
        int remainCr = totalCr - rewardCr;
        int siphonCr = Mathf.CeilToInt(remainCr * config.siphonRate);
        int bossPowerCr = rewardCr + siphonCr + overflowDebt;

        int rewardTier = config.TierFrom(rewardCr);
        int rawBossTier = config.TierFrom(bossPowerCr);
        int bossTier = Mathf.Min(rawBossTier, rewardTier + config.bossTierCapDelta);
        bossTier = Mathf.Clamp(bossTier, 0, 4);

        int maxCrForBossTier = config.MaxCrForTier(bossTier);
        bossPowerCr = Mathf.Min(bossPowerCr, maxCrForBossTier);

        int debtApplied = Mathf.Max(0, bossPowerCr - rewardCr - siphonCr);

        return new PortalOfferResult
        {
            totalCr = totalCr,
            rewardCr = rewardCr,
            siphonCr = siphonCr,
            overflowDebtApplied = debtApplied,
            bossPowerCr = bossPowerCr,
            rewardTier = rewardTier,
            bossTier = bossTier,
            offerPercent = offerPercent
        };
    }
}
