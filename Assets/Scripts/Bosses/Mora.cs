using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed class Mora : KitGuardian
{
    private const string Song = "Siren Song";
    private const string Sweep = "Marsh Claw Sweep";
    private const string Pulse = "Mist Pulse";
    private const float SongDuration = 5f;
    private const float InitialMistRadius = 3.5f * Tile;
    private const float MeleeRange = 4f * Tile;
    private const int CrocodileCap = 4;

    [SerializeField] private GameObject crocodilePrefab;
    [SerializeField] private float songInterruptDamage = 22f;

    private static readonly Color Teal = new Color(.32f, .90f, .79f);
    private static readonly Color Poison = new Color(.54f, .79f, .30f, .76f);
    private static readonly (float songCooldown, float crocodileCadence, float interruptMultiplier,
        float mistRadius, float mistGrowth, float sweepCooldown, float pulseCooldown)[] Tiers =
    {
        (16f, 2f, 1f, 6.5f, 1f, 5.5f, 10f),
        (14.8f, 1.8f, 1.05f, 6.8f, 1f, 5.2f, 9.4f),
        (13.8f, 1.6f, 1.10f, 7.2f, 1f, 4.9f, 8.8f),
        (13.8f, 1.5f, 1.15f, 7.6f, 1.15f, 4.6f, 8.3f),
        (12.8f, 1.35f, 1.20f, 8f, 1.25f, 4.3f, 7.6f),
    };

    private readonly List<EnemyBase> crocodiles = new List<EnemyBase>(CrocodileCap);
    private LineRenderer mist;
    private float mistRadius;
    private float mistUntil;
    private float nextMistTick;
    private float nextSong;
    private float nextSweep;
    private float nextPulse;
    private bool channeling;
    private float channelDamage;
    private float channelStarted;
    private float nextCrocodile;
    private Vector2 attackOrigin;
    private Vector2 aim;

    private void Awake() => ConfigureStats(200f, 7.5f, 2.7f, 4f, 8f);

    public override void ReceiveDamage(DamageInfo damage)
    {
        float before = currentHealth;
        base.ReceiveDamage(damage);
        CheckInterrupt(before - currentHealth, damage.knockbackForce > 0f);
    }

    public override void StatusDamage(DamageInfo damage)
    {
        float before = currentHealth;
        base.StatusDamage(damage);
        CheckInterrupt(before - currentHealth, false);
    }

    public override void ForceStun(float duration)
    {
        CancelSong();
        base.ForceStun(duration);
    }

    protected override void CheckPhaseTransitions()
    {
        float health = currentHealth / stats.maxHealth;
        currentPhase = health <= .30f ? 3 : health <= .60f ? 2 : 1;
    }

    private void CheckInterrupt(float damage, bool knockedBack)
    {
        if (!channeling || currentState == EnemyState.Dead) return;
        channelDamage += Mathf.Max(0f, damage);
        if (knockedBack || channelDamage >= songInterruptDamage * Tiers[currentBossTier].interruptMultiplier)
            CancelSong();
    }

    private void CancelSong()
    {
        if (!channeling) return;
        channeling = false;
        nextSong = Mathf.Max(nextSong, Time.time + 6f);
        mistUntil = Time.time;
        if (mist != null)
        {
            mist.gameObject.SetActive(false);
            Destroy(mist.gameObject);
        }
    }

    protected override string ChooseNextAttack(float distance)
    {
        if (distance <= 12f * Tile && Reached(nextSong)) return Song;
        if (distance <= MeleeRange && Reached(nextPulse)) return Pulse;
        if (distance <= MeleeRange && Reached(nextSweep)) return Sweep;
        return "None";
    }

    protected override IEnumerator BossAttackWindup(string attackName)
    {
        attackOrigin = Position;
        aim = AimAt(PlayerPosition);
        switch (attackName)
        {
            case Song:
                Ring(attackOrigin, InitialMistRadius, Teal, .95f);
                Ring(attackOrigin, InitialMistRadius * .68f, Teal, .95f);
                yield return new WaitForSeconds(.95f);
                break;
            case Sweep:
                Cone(attackOrigin, aim, MeleeRange, 35f, Teal, .55f);
                yield return new WaitForSeconds(.55f);
                break;
            case Pulse:
                Ring(attackOrigin, MeleeRange, Teal, .65f);
                yield return new WaitForSeconds(.65f);
                break;
        }
    }

    protected override void ExecuteBossAttack(string attackName)
    {
        var tier = Tiers[currentBossTier];
        switch (attackName)
        {
            case Song:
                channeling = true;
                channelStarted = Time.time;
                channelDamage = 0f;
                nextSong = Time.time + (currentPhase >= 2 ? Mathf.Min(14f, tier.songCooldown) : tier.songCooldown);
                nextCrocodile = Time.time + CrocodileCadence();
                nextMistTick = Time.time + 1f;
                mistRadius = InitialMistRadius;
                mistUntil = Time.time + SongDuration + 2f;
                mist = Ring(Position, mistRadius, Poison, SongDuration + 2f, "Poison Mist");
                break;
            case Sweep:
                nextSweep = Time.time + tier.sweepCooldown;
                Cone(attackOrigin, aim, MeleeRange, 35f, Poison, .20f);
                HitCone(attackOrigin, aim, MeleeRange, 35f, 10f);
                break;
            case Pulse:
                nextPulse = Time.time + (currentPhase >= 3 ? Mathf.Min(8.5f, tier.pulseCooldown) : tier.pulseCooldown);
                Ring(attackOrigin, MeleeRange, Poison, .23f);
                if (HitCircle(attackOrigin, MeleeRange, 7.5f))
                    PlayerController.Instance.MoveFromGuardianHit(PlayerPosition - attackOrigin, 2.5f * Tile);
                break;
        }
    }

    protected override IEnumerator BossAttackRecovery(string attackName)
    {
        while (attackName == Song && channeling) yield return null;
        yield return new WaitForSeconds(.22f);
    }

    protected override void CustomUpdateLogic()
    {
        if (currentState == EnemyState.Dead) return;
        if (channeling)
        {
            if (statusMgr.HasStatus(StatusType.Freeze)) CancelSong();
            else AdvanceSong();
        }

        if (Reached(mistUntil)) return;
        UpdateRing(mist, Position, mistRadius);
        if (Reached(nextMistTick))
        {
            HitCircle(Position, mistRadius, 2.5f, DamageElement.Poison);
            nextMistTick += 1f;
        }
    }

    private void AdvanceSong()
    {
        var tier = Tiers[currentBossTier];
        float maxTiles = currentPhase >= 2 ? Mathf.Max(7f, tier.mistRadius) : tier.mistRadius;
        float elapsed = Time.time - channelStarted;
        mistRadius = Mathf.Lerp(InitialMistRadius, maxTiles * Tile, Mathf.Clamp01(elapsed / SongDuration * tier.mistGrowth));
        if (elapsed >= SongDuration)
        {
            channeling = false;
            return;
        }
        if (!Reached(nextCrocodile)) return;
        SummonCrocodile();
        nextCrocodile += CrocodileCadence();
    }

    private float CrocodileCadence() => currentPhase >= 3
        ? Mathf.Min(1.5f, Tiers[currentBossTier].crocodileCadence)
        : Tiers[currentBossTier].crocodileCadence;

    private void SummonCrocodile()
    {
        crocodiles.RemoveAll(add => add == null || add.currentState == EnemyState.Dead);
        if (crocodilePrefab == null || crocodiles.Count >= CrocodileCap) return;

        Vector2 spawn = InArena(Position + Rotated(AimAt(PlayerPosition), Random.Range(110f, 250f)) * (5f * Tile));
        if (Vector2.Distance(spawn, PlayerPosition) < 1.75f * Tile) return;
        var crocodile = Instantiate(crocodilePrefab, spawn, Quaternion.identity).GetComponent<EnemyBase>();
        if (crocodile != null) crocodiles.Add(crocodile);
    }

    private void OnDestroy()
    {
        foreach (var crocodile in crocodiles)
        {
            if (crocodile != null) Destroy(crocodile.gameObject);
        }
    }
}
