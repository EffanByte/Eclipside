using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed class Ignath : KitGuardian
{
    private const string Geysers = "Magma Geysers";
    private const string Hurl = "Burning Obsidian Hurl";
    private const string Stomp = "Titan Stomp";
    private const float GeyserRadius = 1.65f * Tile;
    private const float HurlRadius = 1.8f * Tile;
    private const float StompRadius = 4.3f * Tile;
    private const float CrackHalfWidth = 0.42f * Tile;
    private const float FrostWindow = 4f;

    [SerializeField] private float frostDamageThreshold = 20f;

    private static readonly Color Fire = new Color(1f, 0.49f, 0.17f);
    private static readonly Color Burn = new Color(0.91f, 0.24f, 0.07f, 0.72f);
    private static readonly Color Cold = new Color(0.36f, 0.76f, 1f);
    private static readonly (float frostThreshold, float geyserCooldown, int minGeysers, int maxGeysers,
        float spacing, float scorch, float hurlCooldown, float puddle, float stompCooldown,
        int minCracks, int maxCracks, float crackDelay, float crackStagger)[] Tiers =
    {
        (1f, 9f, 3, 5, .20f, 2.5f, 6.5f, 3f, 10.5f, 3, 4, .80f, 0f),
        (.95f, 8.4f, 4, 5, .18f, 2.8f, 6f, 3.2f, 10f, 4, 4, .80f, 0f),
        (.90f, 7.8f, 5, 5, .16f, 3.2f, 5.6f, 3.5f, 9.6f, 4, 4, .75f, 0f),
        (.85f, 7.8f, 5, 5, .16f, 3.2f, 5.6f, 3.5f, 9.6f, 4, 4, .75f, .12f),
        (.80f, 7.2f, 5, 5, .14f, 3.6f, 5.2f, 3.8f, 9f, 4, 4, .70f, .10f),
    };

    private readonly Queue<(float time, float damage)> recentFrost = new Queue<(float, float)>();
    private float frostTotal;
    private float cooledUntil;
    private bool processingIceHit;
    private LineRenderer cooledAura;
    private float nextGeysers;
    private float nextHurl;
    private float nextStomp;
    private Vector2 attackOrigin;
    private Vector2 target;
    private Vector2[] geyserCenters;
    private bool IsCooled => !Reached(cooledUntil);

    private void Awake() => ConfigureStats(220f, 7.5f, 2.3f, 3f, 6f);

    protected override void Start()
    {
        base.Start();
        statusMgr.OnStatusApplied += HandleFrostStatus;
    }

    private void OnDestroy()
    {
        if (statusMgr != null) statusMgr.OnStatusApplied -= HandleFrostStatus;
    }

    public override void ReceiveDamage(DamageInfo damage)
    {
        processingIceHit = damage.element == DamageElement.Ice;
        base.ReceiveDamage(damage);
        processingIceHit = false;
    }

    protected override float ModifyIncomingDamage(float damage, DamageInfo hit)
    {
        float multiplier = IsCooled ? 1.25f : 1f;
        if (hit.element == DamageElement.Ice) AccumulateFrost(damage);
        return damage * multiplier;
    }

    protected override float ModifyIncomingStatusDamage(float damage, DamageInfo hit) =>
        damage * (IsCooled ? 1.25f : 1f);

    private void HandleFrostStatus(StatusType status)
    {
        if (status != StatusType.Freeze) return;
        statusMgr.ClearStatus(StatusType.Freeze);
        if (!processingIceHit) AccumulateFrost(8f);
    }

    private void AccumulateFrost(float amount)
    {
        if (IsCooled || amount <= 0f) return;
        while (recentFrost.Count != 0 && Reached(recentFrost.Peek().time + FrostWindow))
            frostTotal -= recentFrost.Dequeue().damage;
        recentFrost.Enqueue((Time.time, amount));
        frostTotal += amount;
        if (frostTotal < frostDamageThreshold * Tiers[currentBossTier].frostThreshold) return;

        recentFrost.Clear();
        frostTotal = 0f;
        cooledUntil = Time.time + FrostWindow;
        cooledAura = Ring(Position, 1.75f * Tile, Cold, FrostWindow, "Cooled");
    }

    protected override void CustomUpdateLogic()
    {
        if (IsCooled) UpdateRing(cooledAura, Position, 1.75f * Tile);
    }

    protected override void CheckPhaseTransitions()
    {
        float health = currentHealth / stats.maxHealth;
        currentPhase = health <= .30f ? 3 : health <= .60f ? 2 : 1;
    }

    protected override string ChooseNextAttack(float distance)
    {
        if (distance <= StompRadius && Reached(nextStomp)) return Stomp;
        if (distance > 4f * Tile && Reached(nextHurl)) return Hurl;
        if (Reached(nextGeysers)) return Geysers;
        return "None";
    }

    protected override IEnumerator BossAttackWindup(string attackName)
    {
        attackOrigin = Position;
        target = InArena(PlayerPosition);
        var tier = Tiers[currentBossTier];
        if (attackName == Geysers)
        {
            int min = Mathf.Max(tier.minGeysers, currentPhase >= 2 ? 4 : 3);
            int count = Random.Range(min, tier.maxGeysers + 1);
            geyserCenters = new Vector2[count];
            Vector2 across = Vector2.Perpendicular(AimAt(target));
            for (int i = 0; i < count; i++)
            {
                // Spread across one line so running across the short side always exits the pattern.
                Vector2 offset = across * (i == 0 ? 0 : (i % 2 == 0 ? -1 : 1) * ((i + 1) / 2) * (3.8f * Tile));
                geyserCenters[i] = InArena(target + offset, GeyserRadius * .55f);
                Ring(geyserCenters[i], GeyserRadius, Fire, .95f + tier.spacing * i);
            }
            yield return new WaitForSeconds(.95f);
        }
        else if (attackName == Hurl)
        {
            Ring(attackOrigin, .48f, Fire, .55f);
            Ring(target, HurlRadius, Fire, .55f + .42f);
            yield return new WaitForSeconds(.55f);
        }
        else
        {
            Ring(attackOrigin, StompRadius, Fire, .85f);
            yield return new WaitForSeconds(.85f);
        }
    }

    protected override void ExecuteBossAttack(string attackName)
    {
        var tier = Tiers[currentBossTier];
        switch (attackName)
        {
            case Geysers:
                nextGeysers = Time.time + tier.geyserCooldown;
                StartCoroutine(EruptGeysers(geyserCenters, tier.spacing, tier.scorch));
                break;
            case Hurl:
                nextHurl = Time.time + tier.hurlCooldown;
                StartCoroutine(LobObsidian(attackOrigin, target, Mathf.Max(tier.puddle, currentPhase >= 2 ? 3.5f : 3f)));
                break;
            case Stomp:
                nextStomp = Time.time + tier.stompCooldown;
                StartCoroutine(Shockwave(attackOrigin, 0f, StompRadius, .26f, 15f, Fire));
                int min = Mathf.Max(tier.minCracks, currentPhase >= 3 ? 4 : 3);
                StartCoroutine(EruptCracks(attackOrigin, AimAt(target), Random.Range(min, tier.maxCracks + 1), tier.crackDelay, tier.crackStagger));
                break;
        }
    }

    protected override IEnumerator BossAttackRecovery(string attackName)
    {
        yield return new WaitForSeconds(.35f);
    }

    private IEnumerator EruptGeysers(Vector2[] centers, float spacing, float scorch)
    {
        foreach (Vector2 center in centers)
        {
            Ring(center, GeyserRadius, Fire, .22f, "Magma Eruption");
            HitCircle(center, GeyserRadius, 12.5f, DamageElement.Fire);
            StartCoroutine(GroundHazard(center, GeyserRadius, Burn, HazardDuration(scorch), 1.5f));
            yield return new WaitForSeconds(spacing);
        }
    }

    private IEnumerator LobObsidian(Vector2 origin, Vector2 landing, float duration)
    {
        const float flightTime = .42f;
        var visual = Ring(origin, .20f, Fire, flightTime + .05f, "Burning Obsidian");
        float started = Time.time;
        while (Time.time < started + flightTime)
        {
            float progress = (Time.time - started) / flightTime;
            UpdateRing(visual, Vector2.Lerp(origin, landing, progress) + Vector2.up * (Mathf.Sin(progress * Mathf.PI) * .55f), .20f);
            yield return null;
        }
        if (visual != null) Destroy(visual.gameObject);
        Ring(landing, HurlRadius, Fire, .20f);
        HitCircle(landing, HurlRadius, 10f, DamageElement.Fire);
        StartCoroutine(GroundHazard(landing, HurlRadius, Burn, HazardDuration(duration), 2f));
    }

    private IEnumerator EruptCracks(Vector2 center, Vector2 aim, int count, float delay, float stagger)
    {
        Vector2[] starts = new Vector2[count];
        Vector2[] ends = new Vector2[count];
        for (int i = 0; i < count; i++)
        {
            Vector2 ray = Rotated(aim, 360f * i / count + 18f);
            starts[i] = center + ray * (1.8f * Tile);
            ends[i] = InArena(center + ray * (8f * Tile));
            Segment(starts[i], ends[i], CrackHalfWidth, Burn, 3.5f);
        }
        yield return new WaitForSeconds(delay);
        bool hit = false;
        for (int i = 0; i < count; i++)
        {
            Segment(starts[i], ends[i], CrackHalfWidth, Fire, .23f);
            if (!hit && DistanceToSegment(PlayerPosition, starts[i], ends[i]) <= CrackHalfWidth)
                hit = HitPlayer(center, 10f, DamageElement.Fire);
            if (stagger > 0f && i + 1 < count) yield return new WaitForSeconds(stagger);
        }
    }

    private float HazardDuration(float duration) => duration * (IsCooled ? .70f : 1f);
}
