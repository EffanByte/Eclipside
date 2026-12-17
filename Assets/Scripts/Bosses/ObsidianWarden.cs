using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class ObsidianWarden : BossBase
{
    [Header("Warden Settings")]
    public GameObject crystalSpikePrefab;

    [Header("Phases (Boss Bible: 60% / 30%)")]
    [SerializeField] private float phaseOneHpThreshold = 0.6f;
    [SerializeField] private float phaseTwoHpThreshold = 0.3f;

    // --- Locked Kit Constants (telegraphs, damage, sizes, arcs) ---
    private const float SlamRadius = 2.2f;
    private const float SlamDamage = 12.5f;
    private const float SlamTelegraph = 0.85f;
    private const float PulseRadius = 3.0f;
    private const float PulseDamage = 7.5f;
    private const float PulseTelegraph = 0.6f;
    private const float SpikeDamage = 7.5f;
    private const float PlayerHitRecovery = 0.75f;

    // --- Tier / Phase Tuning ---
    private ObsidianWardenTierPreset tierPreset;
    private float coreDamageBonus = 1.4f;

    // --- Turn Rate & Facing ---
    [Tooltip("Degrees per second. Low value prevents instant snapping to player.")]
    [SerializeField] private float maxTurnSpeed = 90f;

    private Vector2 currentFacingDir = Vector2.down;
    private bool isFacingLocked = false;

    // --- Back Arc Tracker ---
    private float timePlayerInBackArc = 0f;
    private float lastSlamTime = -999f;
    private float lastPulseTime = -999f;
    private float nextPlayerHitTime;
    private readonly List<HazardSpike> activeSpikes = new List<HazardSpike>();

    private const float TILE = 0.3f;

    private void Awake()
    {
        if (string.IsNullOrWhiteSpace(bossName)) bossName = "Obsidian Warden";

        // Boss Bible stat profile: 18 hearts, 0.75-hearts contact, 2.4 u/s, 2-5 tiles
        stats = new EnemyStats();
        stats.maxHealth = isElite ? 200f : 180f;
        stats.contactDamage = isElite ? 10f : 7.5f;
        stats.damage = isElite ? 15f : 12.5f;
        stats.moveSpeed = isElite ? 2.6f : 2.4f;
        stats.attackCooldown = 3.0f;
        stats.preferredRangeMin = 2f * TILE;
        stats.preferredRangeMax = 5f * TILE;
        stats.attackRange = 5f * TILE;
        stats.aggroRadius = 15f * TILE;
        stats.moveSpeed *= TILE;

        if (tierPreset == null)
        {
            tierPreset = new ObsidianWardenTierPreset();
        }
    }

    // ---------------------------------------------------------
    // CHAOS RESIDUE TIER (CR presets set the baseline; Boss Bible
    // phases escalate on top, clamped to CR floors/caps/locks)
    // ---------------------------------------------------------
    public override void ApplyBossTier(int tier)
    {
        base.ApplyBossTier(tier);

        ChaosResidueConfig config = ChaosResidueManager.Instance != null ? ChaosResidueManager.Instance.Config : null;
        tierPreset = config != null ? config.GetObsidianWardenPreset(currentBossTier) : new ObsidianWardenTierPreset();
    }

    private float EffectiveSlamCooldown
    {
        get
        {
            float baseline = tierPreset != null ? tierPreset.slamCooldown : 8.5f;
            float phaseDelta = currentPhase >= 2 ? 1.0f : 0f;
            return Mathf.Max(6.6f, baseline - phaseDelta);
        }
    }

    private float EffectiveSpikeDuration
    {
        get
        {
            float baseline = tierPreset != null ? tierPreset.spikeDuration : 3.5f;
            float phaseDelta = currentPhase >= 2 ? 0.5f : 0f;
            return Mathf.Min(4.6f, baseline + phaseDelta);
        }
    }

    private int EffectiveSpikeCount
    {
        get
        {
            int baseline = tierPreset != null ? tierPreset.spikeCount : 8;
            int phaseBonus = currentPhase >= 3 ? 2 : 0;
            return Mathf.Min(12, baseline + phaseBonus);
        }
    }

    private float EffectivePulseTriggerTime => tierPreset != null ? tierPreset.backArcPulseTriggerTime : 1.2f;
    private float EffectivePulseCooldown => tierPreset != null ? tierPreset.backArcPulseCooldown : 6.0f;
    private float EffectiveFacingLock => tierPreset != null ? tierPreset.facingLockSeconds : 0.4f;
    private int DelayedBloomSpikes => tierPreset != null ? tierPreset.delayedBloomSpikes : 0;
    private float DelayedBloomDelay => tierPreset != null ? tierPreset.delayedBloomDelay : 1.2f;

    // ---------------------------------------------------------
    // PHASES (Boss Bible: 60% / 30%)
    // ---------------------------------------------------------
    protected override void CheckPhaseTransitions()
    {
        float hpPercentage = currentHealth / stats.maxHealth;

        if (currentPhase == 1 && hpPercentage <= phaseOneHpThreshold)
        {
            currentPhase = 2;
            Debug.Log("<color=magenta>[Warden] Phase 2: slam cadence up, bloom lasts longer.</color>");
        }
        else if (currentPhase == 2 && hpPercentage <= phaseTwoHpThreshold)
        {
            currentPhase = 3;
            coreDamageBonus = 1.5f;
            Debug.Log("<color=magenta>[Warden] Phase 3: extra bloom spikes, core takes +50% damage.</color>");
        }
    }

    // ---------------------------------------------------------
    // CUSTOM ROTATION & FACING (THE TWIST)
    // ---------------------------------------------------------
    protected override void HandleSpriteRotation(Vector2 direction)
    {
        if (isFacingLocked || direction == Vector2.zero) return;

        float targetAngle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        float currentAngle = Mathf.Atan2(currentFacingDir.y, currentFacingDir.x) * Mathf.Rad2Deg;

        float newAngle = Mathf.MoveTowardsAngle(currentAngle, targetAngle, maxTurnSpeed * Time.deltaTime);

        currentFacingDir = new Vector2(Mathf.Cos(newAngle * Mathf.Deg2Rad), Mathf.Sin(newAngle * Mathf.Deg2Rad));

        if (movementType == MovementType.Rotate)
        {
            transform.rotation = Quaternion.AngleAxis(newAngle, Vector3.forward);
        }
        else if (movementType == MovementType.Flip)
        {
            spriteRenderer.flipX = currentFacingDir.x > 0;
        }
    }

    // ---------------------------------------------------------
    // SHIELD & WEAKSPOT LOGIC (DAMAGE MODIFIER)
    // ---------------------------------------------------------
    protected override float ModifyIncomingDamage(float currentCalculatedDamage, DamageInfo dmg)
    {
        if (currentState == EnemyState.Dead) return currentCalculatedDamage;

        Vector2 damageDir = (dmg.sourcePosition - (Vector2)transform.position).normalized;
        float angle = Vector2.Angle(currentFacingDir, damageDir);

        // FRONT ARC (120 degrees -> 60 on each side)
        if (angle <= 60f)
        {
            // Standardized choice: NULLIFY ranged/magic (not reflect)
            if (dmg.style == AttackStyle.Ranged)
            {
                Debug.Log("<color=magenta>[Warden] Nullified magic attack with Crystal Shield!</color>");
                return 0f;
            }

            // Melee Frontal Armor (-70% damage -> takes 30%)
            return currentCalculatedDamage * 0.3f;
        }

        // BACK ARC (120 degrees -> > 120 from front)
        if (angle >= 120f)
        {
            // Meteor Core Exposed (+40%, +50% in phase 3)
            StartCoroutine(statusMgr.FlashSpriteRoutine(DamageElement.Poison));
            return currentCalculatedDamage * coreDamageBonus;
        }

        // SIDES (Normal damage)
        return currentCalculatedDamage;
    }

    // ---------------------------------------------------------
    // AI PRIORITY & ATTACK SELECTION
    // ---------------------------------------------------------
    protected override void CustomUpdateLogic()
    {
        if (playerTarget == null || currentState == EnemyState.Dead) return;

        Vector2 dirToPlayer = (playerTarget.position - transform.position).normalized;
        float angle = Vector2.Angle(currentFacingDir, dirToPlayer);

        if (angle >= 120f) timePlayerInBackArc += Time.deltaTime;
        else timePlayerInBackArc = 0f;
    }

    protected override string ChooseNextAttack(float distanceToPlayer)
    {
        // Priority 1: Back-Core Pulse (anti-camp, not a flank killer)
        if (timePlayerInBackArc >= EffectivePulseTriggerTime && Time.time >= lastPulseTime + EffectivePulseCooldown)
        {
            return "BackCorePulse";
        }

        // Priority 2: Obsidian Slam
        if (distanceToPlayer <= stats.preferredRangeMax && Time.time >= lastSlamTime + EffectiveSlamCooldown)
        {
            return "ObsidianSlam";
        }

        return "None";
    }

    // ---------------------------------------------------------
    // ATTACK EXECUTION
    // ---------------------------------------------------------
    protected override IEnumerator BossAttackWindup(string attackName)
    {
        rb.linearVelocity = Vector2.zero;

        if (attackName == "ObsidianSlam")
        {
            isFacingLocked = true;
            if (anim != null) anim.SetTrigger("Slam");

            yield return new WaitForSeconds(SlamTelegraph);
        }
        else if (attackName == "BackCorePulse")
        {
            isFacingLocked = true;
            if (anim != null) anim.SetTrigger("Pulse");

            spriteRenderer.color = Color.magenta;
            yield return new WaitForSeconds(PulseTelegraph);
            spriteRenderer.color = Color.white;
        }
    }

    protected override void ExecuteBossAttack(string attackName)
    {
        if (attackName == "ObsidianSlam")
        {
            float radius = SlamRadius * TILE;
            HitPlayerInRadius(radius, new DamageInfo(SlamDamage, DamageElement.Physical,
                AttackStyle.MeleeHeavy, transform.position));

            if (crystalSpikePrefab != null)
            {
                SpawnSpikeRing(radius);
            }

            lastSlamTime = Time.time;
        }
        else if (attackName == "BackCorePulse")
        {
            HitPlayerInRadius(PulseRadius * TILE, new DamageInfo(PulseDamage, DamageElement.Magic,
                AttackStyle.Environment, transform.position, 20f));

            lastPulseTime = Time.time;
            timePlayerInBackArc = 0f;
        }
    }

    protected override void OnTriggerStay2D(Collider2D collision)
    {
        if (!stats.dealsContactDamage || !isContactReady || !collision.CompareTag("Player") ||
            statusMgr == null || statusMgr.HasStatus(StatusType.Freeze)) return;

        PlayerController player = collision.GetComponentInParent<PlayerController>();
        var hit = new DamageInfo(stats.contactDamage, DamageElement.Physical,
            AttackStyle.MeleeLight, transform.position, 1f);
        if (TryDamagePlayer(player, hit)) StartCoroutine(ContactCooldownRoutine());
    }

    internal bool TryDamagePlayer(PlayerController player, DamageInfo hit)
    {
        if (player == null || !isActiveAndEnabled || currentState == EnemyState.Dead || Time.time < nextPlayerHitTime)
            return false;

        if (!player.ReceiveDamage(hit, null)) return false;

        nextPlayerHitTime = Time.time + PlayerHitRecovery;
        return true;
    }

    private void HitPlayerInRadius(float radius, DamageInfo hit)
    {
        foreach (Collider2D collider in Physics2D.OverlapCircleAll(transform.position, radius, LayerMask.GetMask("Player")))
        {
            if (TryDamagePlayer(collider.GetComponentInParent<PlayerController>(), hit)) return;
        }
    }

    protected override IEnumerator BossAttackRecovery(string attackName)
    {
        if (attackName == "ObsidianSlam")
        {
            // Facing locked during Slam + tier-scaled window after (the flank window)
            yield return new WaitForSeconds(EffectiveFacingLock);
        }
        else
        {
            yield return new WaitForSeconds(0.2f);
        }

        isFacingLocked = false;
    }

    // ---------------------------------------------------------
    // SPIKE BLOOM HAZARD (always leaves at least one safe lane)
    // ---------------------------------------------------------
    private void SpawnSpikeRing(float radius)
    {
        activeSpikes.RemoveAll(spike => spike == null);
        Vector3 center = transform.position;
        int spikeCount = EffectiveSpikeCount;
        float angleStep = 360f / spikeCount;

        for (int i = 0; i < spikeCount; i++)
        {
            float angleRad = (angleStep * i) * Mathf.Deg2Rad;
            Vector2 offset = new Vector2(Mathf.Cos(angleRad), Mathf.Sin(angleRad)) * radius;
            Vector3 spawnPos = center + (Vector3)offset;

            SpawnSpike(spawnPos, EffectiveSpikeDuration);
        }

        if (DelayedBloomSpikes > 0)
        {
            StartCoroutine(SpawnDelayedBloomSpikes(center, radius, angleStep, DelayedBloomSpikes));
        }
    }

    private IEnumerator SpawnDelayedBloomSpikes(Vector3 center, float radius, float angleStep, int extraSpikes)
    {
        yield return new WaitForSeconds(DelayedBloomDelay);

        float startAngle = angleStep * 0.5f;
        for (int i = 0; i < extraSpikes; i++)
        {
            float angleRad = (startAngle + angleStep * i) * Mathf.Deg2Rad;
            Vector2 offset = new Vector2(Mathf.Cos(angleRad), Mathf.Sin(angleRad)) * radius;
            Vector3 spawnPos = center + (Vector3)offset;

            // Shorter duration so the delayed wave never fully locks the arena
            SpawnSpike(spawnPos, 2.0f);
        }
    }

    private void SpawnSpike(Vector3 spawnPos, float duration)
    {
        GameObject spike = Instantiate(crystalSpikePrefab, spawnPos, Quaternion.identity);

        HazardSpike spikeScript = spike.GetComponent<HazardSpike>();
        if (spikeScript != null)
        {
            spikeScript.Setup(this, SpikeDamage, duration);
            activeSpikes.Add(spikeScript);
        }
    }

    private void OnDestroy()
    {
        foreach (HazardSpike spike in activeSpikes)
        {
            if (spike != null) Destroy(spike.gameObject);
        }
    }
}
