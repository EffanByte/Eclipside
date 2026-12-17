using UnityEngine;

public class AcceleratedTime : EventObject
{
    private GameDirector director;

    protected override void PerformEvent(PlayerController player)
    {
        director = GameDirector.Instance;
        WaveManager waves = director != null ? director.GetComponent<WaveManager>() : null;
        if (waves == null) return;

        director.OnLevelCompleted += GoldPayout;
        waves.spawnStagger /= 2;
    }

    private void GoldPayout()
    {
        PlayerController player = PlayerController.Instance;
        if (player != null) player.AddCurrency(CurrencyType.Rupee, player.rupees);
    }

    private void OnDisable()
    {
        if (director != null) director.OnLevelCompleted -= GoldPayout;
        director = null;
    }
}
