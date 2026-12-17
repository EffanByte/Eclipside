using UnityEngine;

public class CursedChest : EventObject
{
    [SerializeField] private Sprite openVisual;
    [SerializeField] private GameObject lootPedestalPrefab;
    [SerializeField] private WraithboundMimic mimicPrefab;

    public override string GetInteractionPrompt() => isUsed ? "" : "Open Cursed Chest";

    public override void Interact(PlayerController player)
    {
        if (isUsed || player == null || mimicPrefab == null || lootPedestalPrefab == null ||
            FindFirstObjectByType<PortalFightBarrier>() != null) return;
        if (player.DeductCurrency(CurrencyType.Key, 3)) base.Interact(player);
    }

    protected override void PerformEvent(PlayerController player)
    {
        if (Random.value < .5f)
        {
            var mimic = Instantiate(mimicPrefab, transform.position + Vector3.up * .45f, Quaternion.identity);
            mimic.BeginChestFight(this);
            GetComponent<SpriteRenderer>().enabled = false;
            return;
        }

        GetComponent<SpriteRenderer>().sprite = openVisual;
        ItemData item = GameDatabase.Instance.GetRandomItem(ItemRarity.Mythical);
        if (item == null) return;

        var loot = Instantiate(lootPedestalPrefab, transform.position + Vector3.up * .2f, Quaternion.identity);
        loot.GetComponent<LootPedestal>().Setup(item);
        StatisticsManager.Instance?.IncrementStat("CHESTS_OPENED");
    }

    internal void ShowBurnedVisual()
    {
        var image = GetComponent<SpriteRenderer>();
        image.sprite = openVisual;
        image.color = new Color(.36f, .27f, .30f);
        image.enabled = true;
    }
}
