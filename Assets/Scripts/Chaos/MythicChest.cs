using System.Collections.Generic;
using UnityEngine;

public class MythicChest : TimedChest
{
    protected override ItemData ResolveReward(float roll, float playerLuck)
    {
        List<ItemData> mythicRewards = new List<ItemData>();
        PlayerController player = PlayerController.Instance;

        List<WeaponData> eligibleWeapons = GetEligibleWeapons();
        for (int i = 0; i < eligibleWeapons.Count; i++)
        {
            if (eligibleWeapons[i].rarity == ItemRarity.Mythical
                && (player == null || player.CanEquipWeapon(eligibleWeapons[i])))
            {
                mythicRewards.Add(eligibleWeapons[i]);
            }
        }

        List<ItemData> eligibleItems = GetEligibleItems();
        for (int i = 0; i < eligibleItems.Count; i++)
        {
            if (eligibleItems[i].rarity == ItemRarity.Mythical)
            {
                mythicRewards.Add(eligibleItems[i]);
            }
        }

        if (mythicRewards.Count > 0)
        {
            return mythicRewards[Random.Range(0, mythicRewards.Count)];
        }

        return base.ResolveReward(roll, playerLuck);
    }

    public override string GetInteractionPrompt()
    {
        return LocalizationManager.GetString(LocalizationManager.DefaultTable, "portal.chest.mythic_prompt", "Open Mythic Chest");
    }
}
