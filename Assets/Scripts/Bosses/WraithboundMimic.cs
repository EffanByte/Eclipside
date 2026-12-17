using System.Collections;
using UnityEngine;

public sealed class WraithboundMimic : KitGuardian
{
    private const string Crash = "Lid Crash";
    private const string Latch = "Tongue Latch";
    private const string Spit = "Rune Spit";
    private const float LidRadius = 2.5f * Tile;
    private const float ShockwaveRange = 9f * Tile;
    private const float TongueRange = 10f * Tile;
    private const float TongueWidth = .45f * Tile;
    private static readonly Color Runes = new Color(.78f, .45f, 1f);
    private PortalFightBarrier chestBarrier;
    private CursedChest chest;
    private float nextCrash;
    private float nextLatch;
    private float nextSpit;
    private float nextConfusion;
    private Vector2 attackOrigin;
    private Vector2 aim;

    private void Awake() => ConfigureStats(140f, 10f, 2.9f, 2f, 6f);

    internal void BeginChestFight(CursedChest source)
    {
        chest = source;
        chestBarrier = PortalFightBarrier.Activate(chest.transform.position, 12f);
        SetArena(chestBarrier);
        SetKillRewards(0, EnemyStats.expReward);
    }

    protected override void CheckPhaseTransitions()
    {
        if (currentHealth <= stats.maxHealth * .5f) currentPhase = 2;
    }

    protected override string ChooseNextAttack(float distance)
    {
        if (distance > 5f * Tile && distance <= TongueRange && Reached(nextLatch)) return Latch;
        if (distance <= ShockwaveRange && Reached(nextCrash)) return Crash;
        if (distance <= 12f * Tile && Reached(nextSpit)) return Spit;
        return "None";
    }

    protected override IEnumerator BossAttackWindup(string attackName)
    {
        attackOrigin = Position;
        aim = AimAt(PlayerPosition);
        switch (attackName)
        {
            case Crash:
                Ring(attackOrigin, LidRadius, Runes, .95f);
                Ring(attackOrigin, ShockwaveRange, Runes, .95f);
                yield return new WaitForSeconds(.95f);
                break;
            case Latch:
                Segment(attackOrigin, attackOrigin + aim * TongueRange, TongueWidth, Runes, .75f);
                yield return new WaitForSeconds(.75f);
                break;
            case Spit:
                Cone(attackOrigin, aim, 4f * Tile, 35f, Runes, .6f);
                yield return new WaitForSeconds(.6f);
                break;
        }
    }

    protected override void ExecuteBossAttack(string attackName)
    {
        switch (attackName)
        {
            case Crash:
                nextCrash = Time.time + 10f;
                var status = Reached(nextConfusion) ? StatusType.Confusion : StatusType.None;
                bool hitCenter = HitCircle(attackOrigin, LidRadius, 15f, DamageElement.Psychic, status);
                if (hitCenter && status == StatusType.Confusion) BlockConfusion();
                StartCoroutine(Shockwave(attackOrigin, LidRadius, ShockwaveRange, .41f, hitCenter ? 0f : 12.5f,
                    Runes, StatusType.Confusion, () => Reached(nextConfusion), BlockConfusion));
                break;
            case Latch:
                nextLatch = Time.time + (currentPhase == 1 ? 8.5f : 7.8f);
                Vector2 end = attackOrigin + aim * TongueRange;
                Segment(attackOrigin, end, TongueWidth, Runes, .24f);
                if (playerTarget != null && DistanceToSegment(PlayerPosition, attackOrigin, end) <= TongueWidth &&
                    HitPlayer(attackOrigin, 5f, DamageElement.Physical, StatusType.Vulnerable, 1f))
                {
                    Vector2 pull = attackOrigin - PlayerPosition;
                    PlayerController.Instance.MoveFromGuardianHit(pull, pull.magnitude - 1.5f * Tile);
                }
                break;
            case Spit:
                nextSpit = Time.time + (currentPhase == 1 ? 6.5f : 5.8f);
                for (int i = -1; i <= 1; i++)
                    StartCoroutine(Projectile(attackOrigin, Rotated(aim, i * 35f), 4.8f, 5f, .15f, 7.5f, Runes,
                        DamageElement.Poison, StatusType.Poison, 4f, 2.5f));
                break;
        }
    }

    protected override IEnumerator BossAttackRecovery(string attackName)
    {
        yield return new WaitForSeconds(.25f);
    }

    private void BlockConfusion() => nextConfusion = Time.time + 11f;

    protected override void OnDeath()
    {
        if (chest != null) chest.ShowBurnedVisual();
        ReleaseBoundary();
        base.OnDeath();
    }

    private void OnDestroy() => ReleaseBoundary();

    private void ReleaseBoundary()
    {
        if (chestBarrier != null) chestBarrier.Deactivate();
        chestBarrier = null;
    }
}
