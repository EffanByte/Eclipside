using System;
using UnityEngine;

public enum PermanentItemStat
{
    AllDamage,
    MeleeDamage,
    MagicDamage,
    MoveSpeed,
    AttackSpeed,
    CriticalChance
}

[CreateAssetMenu(menuName = "Eclipside/Permanent Item")]
public sealed class PermanentItem : ItemData
{
    [Serializable]
    public struct StatModifier
    {
        public PermanentItemStat stat;
        [Tooltip("Use decimal fractions for percentages. Critical chance uses percentage points.")]
        public float amount;
    }

    public StatModifier[] modifiers = Array.Empty<StatModifier>();
    [Min(1f)] public float criticalDamageScale = 1f;

    public override bool IsPermanent => true;
}
