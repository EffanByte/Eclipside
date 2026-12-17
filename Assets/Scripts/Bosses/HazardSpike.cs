using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class HazardSpike : MonoBehaviour
{
    private ObsidianWarden owner;
    private float damage;

    internal void Setup(ObsidianWarden warden, float damageAmount, float duration)
    {
        owner = warden;
        damage = damageAmount;
        Destroy(gameObject, duration);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (owner == null || !other.CompareTag("Player")) return;

        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null) return;

        owner.TryDamagePlayer(player, new DamageInfo(damage, DamageElement.Physical,
            AttackStyle.Environment, transform.position));
    }
}
