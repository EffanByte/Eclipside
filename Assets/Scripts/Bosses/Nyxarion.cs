using System.Collections;
using UnityEngine;

public sealed class Nyxarion : KitGuardian
{
    private const string Slash = "Light Slash";
    private const string Bind = "Holy Bind";
    private const string Dive = "Feather Dive";
    private const string VoidFlame = "Void Flame Burst";
    private const string Meteors = "Meteor Drop";
    private const string Wings = "Wing Blast";
    private const float BindRadius = 1.15f * Tile;
    private const float DiveRadius = 2.6f * Tile;
    private const float MeteorRadius = 2.25f * Tile;
    private const float WingRadius = 5.2f * Tile;

    private static readonly Color Moonlight = new Color(.68f, .88f, 1f);
    private static readonly Color Eclipse = new Color(.95f, .26f, .50f);
    private static readonly Color Scorch = new Color(.73f, .24f, .41f, .72f);
    private static readonly (float slashCooldown, float bindCooldown, float diveCooldown, float flameCooldown,
        float meteorCooldown, float scorchDuration, float wingCooldown)[] Tiers =
    {
        (4f, 12f, 10.5f, 3.8f, 9.5f, 2.5f, 8f),
        (3.7f, 11f, 10f, 3.6f, 9f, 2.8f, 7.5f),
        (3.4f, 10.5f, 9.6f, 3.4f, 8.6f, 3f, 7.1f),
        (3.4f, 10.5f, 9.6f, 3.2f, 8.2f, 3f, 7.1f),
        (3.1f, 9.8f, 9f, 3f, 7.8f, 3.3f, 6.6f),
    };

    private bool twoPhases;
    private bool swapping;
    private float swapUntil;
    private float coreExposedUntil;
    private LineRenderer phaseRing;
    private LineRenderer coreRing;
    private float nextSlash;
    private float nextBind;
    private float nextDive;
    private float nextFlame;
    private float nextMeteor;
    private float nextWings;
    private float nextHeavy;
    private Vector2 attackOrigin;
    private Vector2 aim;
    private Vector2 target;
    private Vector2[] markers;

    private void Awake()
    {
        ConfigureStats(320f, 10f, 2.9f, 4f, 9f);
        twoPhases = RunSceneTransitionState.Mode == RunMode.Normal;
    }

    protected override void CheckPhaseTransitions()
    {
        if (!twoPhases || swapping || currentPhase != 1 || currentHealth > stats.maxHealth * .5f) return;

        swapping = true;
        swapUntil = Time.time + 2f;
        rb.linearVelocity = Vector2.zero;
        phaseRing = Ring(Position, .45f, Eclipse, 2f, "Eclipse Shift");
    }

    protected override float ModifyIncomingDamage(float damage, DamageInfo hit)
    {
        if (swapping) return damage * .2f;
        if (!Reached(coreExposedUntil)) damage *= 1.25f;
        return twoPhases && currentPhase == 1 ? Mathf.Min(damage, Mathf.Max(0f, currentHealth - .5f * stats.maxHealth)) : damage;
    }

    protected override float ModifyIncomingStatusDamage(float damage, DamageInfo hit) => ModifyIncomingDamage(damage, hit);

    protected override void LogicChasing()
    {
        if (swapping) return;
        base.LogicChasing();
    }

    protected override void CustomUpdateLogic()
    {
        if (currentState == EnemyState.Dead) return;
        if (swapping)
        {
            if (Reached(swapUntil))
            {
                currentPhase = 2;
                swapping = false;
                nextHeavy = Time.time + 1f;
            }
            else
            {
                rb.linearVelocity = Vector2.zero;
                UpdateRing(phaseRing, Position, Mathf.Lerp(2.1f, .45f, (swapUntil - Time.time) / 2f));
            }
        }
        if (!Reached(coreExposedUntil)) UpdateRing(coreRing, Position, .77f * Tile);
    }

    private void LateUpdate()
    {
        if (spriteRenderer == null || spriteRenderer.color.r < .99f || spriteRenderer.color.g < .99f || spriteRenderer.color.b < .99f) return;
        if (currentPhase >= 2) spriteRenderer.color = new Color(.98f, .73f, .81f);
    }

    protected override string ChooseNextAttack(float distance)
    {
        if (swapping || distance > 23f * Tile) return "None";
        if (currentPhase == 1)
        {
            if (distance <= 14f * Tile && Reached(nextDive) && Reached(nextHeavy)) return Dive;
            if (distance <= 12f * Tile && Reached(nextBind)) return Bind;
            return Reached(nextSlash) ? Slash : "None";
        }

        if (distance <= WingRadius && Reached(nextWings) && Reached(nextHeavy)) return Wings;
        if (Reached(nextMeteor) && Reached(nextHeavy)) return Meteors;
        return Reached(nextFlame) ? VoidFlame : "None";
    }

    protected override IEnumerator BossAttackWindup(string attackName)
    {
        attackOrigin = Position;
        target = InArena(PlayerPosition);
        aim = AimAt(target);
        switch (attackName)
        {
            case Slash:
                Cone(attackOrigin, aim, 2.4f * Tile, 34f, Moonlight, .55f);
                yield return new WaitForSeconds(.55f);
                break;
            case Bind:
                PrepareBindMarkers();
                foreach (Vector2 center in markers) Ring(center, BindRadius, Moonlight, .85f);
                yield return new WaitForSeconds(.85f);
                break;
            case Dive:
                Ring(target, DiveRadius, Moonlight, .95f);
                Ring(attackOrigin, .35f, Moonlight, .95f);
                yield return new WaitForSeconds(.95f);
                break;
            case VoidFlame:
                Ring(attackOrigin + aim * .35f, .27f, Eclipse, .5f);
                yield return new WaitForSeconds(.5f);
                break;
            case Meteors:
                PrepareMeteorMarkers();
                foreach (Vector2 center in markers) Ring(center, MeteorRadius, Eclipse, .95f);
                yield return new WaitForSeconds(.95f);
                break;
            case Wings:
                Cone(attackOrigin, aim, WingRadius, 49f, Eclipse, .7f);
                yield return new WaitForSeconds(.7f);
                break;
        }
    }

    protected override void ExecuteBossAttack(string attackName)
    {
        if (swapping) return;
        var tier = Tiers[currentBossTier];
        switch (attackName)
        {
            case Slash:
                nextSlash = Time.time + tier.slashCooldown;
                int waves = currentBossTier == 0 ? Random.Range(1, 3) : 2;
                for (int i = 0; i < waves; i++)
                {
                    float angle = waves == 1 ? 0f : i == 0 ? -15f : 15f;
                    StartCoroutine(Projectile(attackOrigin, Rotated(aim, angle), 5.5f, 8f, .33f, 10f, Moonlight, crescent: true));
                }
                break;
            case Bind:
                nextBind = Time.time + tier.bindCooldown;
                foreach (Vector2 center in markers)
                {
                    if (HitCircle(center, BindRadius, 7.5f, DamageElement.Magic, StatusType.Root, 1.5f)) break;
                }
                break;
            case Dive:
                nextDive = Time.time + tier.diveCooldown;
                rb.position = target;
                Ring(target, DiveRadius, Moonlight, .24f);
                HitCircle(target, DiveRadius, 15f);
                ExposeCore();
                break;
            case VoidFlame:
                nextFlame = Time.time + Mathf.Min(tier.flameCooldown, 3.4f);
                StartCoroutine(Projectile(attackOrigin, aim, 7.5f, 8f, .21f, 10f, Eclipse, DamageElement.Fire));
                break;
            case Meteors:
                nextMeteor = Time.time + tier.meteorCooldown;
                nextHeavy = Time.time + 2.5f;
                bool hit = false;
                foreach (Vector2 center in markers)
                {
                    Ring(center, MeteorRadius, Eclipse, .24f, "Meteor Impact");
                    if (!hit) hit = HitCircle(center, MeteorRadius, 12.5f, DamageElement.Fire);
                    StartCoroutine(GroundHazard(center, MeteorRadius, Scorch, tier.scorchDuration, 0f));
                }
                break;
            case Wings:
                nextWings = Time.time + tier.wingCooldown;
                Cone(attackOrigin, aim, WingRadius, 49f, Eclipse, .24f);
                if (HitCone(attackOrigin, aim, WingRadius, 49f, 12.5f))
                    PlayerController.Instance.MoveFromGuardianHit(PlayerPosition - attackOrigin, 2.5f * Tile);
                ExposeCore();
                break;
        }
    }

    protected override IEnumerator BossAttackRecovery(string attackName)
    {
        yield return new WaitForSeconds(.24f);
    }

    private void PrepareBindMarkers()
    {
        if (currentBossTier >= 4)
        {
            markers = new Vector2[3];
            for (int i = 0; i < markers.Length; i++) markers[i] = InArena(target + Rotated(aim, i * 120f) * (0.9f * Tile));
        }
        else
        {
            Vector2 across = Vector2.Perpendicular(aim) * (.72f * Tile);
            markers = new[] { InArena(target - across), InArena(target + across) };
        }
    }

    private void PrepareMeteorMarkers()
    {
        float health = currentHealth / stats.maxHealth;
        int count = currentBossTier == 0 ? Random.Range(1, 3) : 2;
        if (health < .20f || currentBossTier >= 4 || (currentBossTier >= 3 && health < .35f)) count = 3;
        Vector2 across = Vector2.Perpendicular(aim) * (4.8f * Tile);
        markers = new Vector2[count];
        markers[0] = target;
        if (count >= 2) markers[1] = InArena(target + across);
        if (count >= 3) markers[2] = InArena(target - across);
    }

    private void ExposeCore()
    {
        nextHeavy = Time.time + 2.5f;
        coreExposedUntil = nextHeavy;
        if (coreRing != null) Destroy(coreRing.gameObject);
        coreRing = Ring(Position, .77f * Tile, Moonlight, 2.5f, "Exposed Meteor Core");
    }
}
