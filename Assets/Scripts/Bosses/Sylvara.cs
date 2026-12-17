using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class Sylvara : BossBase
{
    [Header("Vine Lance (Attack)")]
    [SerializeField] private Vector2 vineLanceHitboxSize = new Vector2(0.9f, 8.0f);

    [Header("Grovewell Pond (Sustain)")]
    [SerializeField] private GameObject pondPrefab;
    [SerializeField] private float pondCastTime = 1.0f;

    [Header("Call of the Web (Summons)")]
    [SerializeField] private GameObject aracnolaPrefab;
    [SerializeField] private int maxAracnolas = 4;
    [SerializeField] private float phaseOneHpThreshold = 0.7f;
    [SerializeField] private float phaseTwoHpThreshold = 0.4f;

    // --- Internal State ---
    private GrovewellPond activePond;
    private float lastPondTime = -999f;
    private List<EnemyBase> livingSpiders = new List<EnemyBase>();
    private Vector2 lockedAttackDirection;
    private SylvaraTierPreset tierPreset;
    private int vineLanceCastIndex;

    private const float TILE = 0.3f;

    private void Awake()
    {
        if (string.IsNullOrWhiteSpace(bossName)) bossName = "Sylvara, Spirit of the Grove";
        stats = new EnemyStats();

        stats.maxHealth = isElite ? 220f : 160f;
        stats.contactDamage = isElite ? 10f : 7.5f;
        stats.damage = isElite ? 15f : 10f;
        stats.moveSpeed = isElite ? 2.8f : 2.6f;

        stats.attackCooldown = 3.2f;
        stats.preferredRangeMin = 4f * TILE;
        stats.preferredRangeMax = 7f * TILE;
        stats.attackRange = 8f * TILE;
        stats.aggroRadius = 15f * TILE;

        stats.moveSpeed *= TILE;

        if (tierPreset == null)
        {
            tierPreset = new SylvaraTierPreset();
        }
    }

    // ---------------------------------------------------------
    // CHAOS RESIDUE TIER (CR presets set the baseline; Boss Bible
    // phases escalate on top, clamped to CR floors and locks)
    // ---------------------------------------------------------
    public override void ApplyBossTier(int tier)
    {
        base.ApplyBossTier(tier);

        ChaosResidueConfig config = ChaosResidueManager.Instance != null ? ChaosResidueManager.Instance.Config : null;
        tierPreset = config != null ? config.GetSylvaraPreset(currentBossTier) : new SylvaraTierPreset();
        ApplyCadence();
    }

    private void ApplyCadence()
    {
        stats.attackCooldown = EffectiveVineLanceCooldown;
    }

    private float EffectiveVineLanceCooldown
    {
        get
        {
            float baseline = tierPreset != null ? tierPreset.vineLanceCooldown : 3.2f;
            float phaseDelta = currentPhase >= 2 ? 0.4f : 0f;
            return Mathf.Max(2.8f, baseline - phaseDelta);
        }
    }

    private float EffectivePondCooldown
    {
        get
        {
            float baseline = tierPreset != null ? tierPreset.pondCooldown : 14f;
            float phaseDelta = currentPhase >= 2 ? 2f : 0f;
            return Mathf.Max(12f, baseline - phaseDelta);
        }
    }

    private int WebSpawnCount => tierPreset != null ? tierPreset.webSpawnCount : 2;

    private int DoubleLineEveryNth
    {
        get
        {
            int tierEveryNth = tierPreset != null ? tierPreset.doubleLineEveryNthCast : 0;
            int phaseEveryNth = currentPhase >= 3 ? 3 : 0;

            if (tierEveryNth == 0 && phaseEveryNth == 0) return 0;
            if (tierEveryNth == 0) return phaseEveryNth;
            if (phaseEveryNth == 0) return tierEveryNth;
            return Mathf.Min(tierEveryNth, phaseEveryNth);
        }
    }

    public bool HasFireStatus()
    {
        return statusMgr != null && statusMgr.HasStatus(StatusType.Burn);
    }

    // ---------------------------------------------------------
    // BOSS PHASE LOGIC (Call of the Web)
    // ---------------------------------------------------------
    protected override void CheckPhaseTransitions()
    {
        float hpPercentage = currentHealth / stats.maxHealth;

        if (currentPhase == 1 && hpPercentage <= phaseOneHpThreshold)
        {
            currentPhase = 2;
            ApplyCadence();
            SpawnAracnolas(WebSpawnCount);
        }
        else if (currentPhase == 2 && hpPercentage <= phaseTwoHpThreshold)
        {
            currentPhase = 3;
            ApplyCadence();
            SpawnAracnolas(WebSpawnCount);
        }
    }

    private void SpawnAracnolas(int count)
    {
        if (aracnolaPrefab == null) return;

        livingSpiders.RemoveAll(s => s == null || s.currentState == EnemyState.Dead);
        int amountToSpawn = Mathf.Min(count, maxAracnolas - livingSpiders.Count);

        for (int i = 0; i < amountToSpawn; i++)
        {
            Vector2 randomDir = Random.insideUnitCircle.normalized;
            Vector3 spawnPos = transform.position + (Vector3)(randomDir * (8f * TILE));

            GameObject spider = Instantiate(aracnolaPrefab, spawnPos, Quaternion.identity);
            livingSpiders.Add(spider.GetComponent<EnemyBase>());
        }
        Debug.Log($"[Sylvara] Phase {currentPhase} reached! Summoned {amountToSpawn} Aracnolas.");
    }

    // ---------------------------------------------------------
    // BOSS ATTACK AI
    // ---------------------------------------------------------
    protected override string ChooseNextAttack(float distanceToPlayer)
    {
        // AI Priority 1: If injured and pond is off cooldown -> Cast Pond
        if (currentHealth < stats.maxHealth && activePond == null && Time.time >= lastPondTime + EffectivePondCooldown)
        {
            return "CastPond";
        }

        // AI Priority 2: If too close (<= 3 tiles), reposition (return None to keep moving)
        if (distanceToPlayer <= 3f * TILE)
        {
            return "None";
        }

        // AI Priority 3: Otherwise, Vine Lance
        if (distanceToPlayer <= stats.attackRange)
        {
            return "VineLance";
        }

        return "None";
    }

    // ---------------------------------------------------------
    // BOSS ATTACK EXECUTION
    // ---------------------------------------------------------
    protected override IEnumerator BossAttackWindup(string attackName)
    {
        lockedAttackDirection = (playerTarget.position - transform.position).normalized;

        if (attackName == "VineLance")
        {
            if (anim != null) anim.SetTrigger("Attack");
            yield return new WaitForSeconds(0.75f); // 0.75s Telegraph (locked)
        }
        else if (attackName == "CastPond")
        {
            if (anim != null) anim.SetTrigger("Cast");
            yield return new WaitForSeconds(pondCastTime); // 1.0s Cast (locked)
        }
    }

    protected override void ExecuteBossAttack(string attackName)
    {
        if (attackName == "VineLance")
        {
            vineLanceCastIndex++;

            float lengthTiles = vineLanceHitboxSize.y * TILE;
            float widthTiles = vineLanceHitboxSize.x * TILE;
            float angle = Mathf.Atan2(lockedAttackDirection.y, lockedAttackDirection.x) * Mathf.Rad2Deg;
            Vector2 perpendicular = new Vector2(-lockedAttackDirection.y, lockedAttackDirection.x);

            int doubleLineEveryNth = DoubleLineEveryNth;
            bool useDoubleLine = doubleLineEveryNth > 0 && vineLanceCastIndex % doubleLineEveryNth == 0;

            if (useDoubleLine)
            {
                Vector2 firstCenter = (Vector2)transform.position + lockedAttackDirection * (lengthTiles / 2f) + perpendicular * 0.6f;
                Vector2 secondCenter = (Vector2)transform.position + lockedAttackDirection * (lengthTiles / 2f) - perpendicular * 0.6f;
                CastVineLance(firstCenter, widthTiles, lengthTiles, angle);
                CastVineLance(secondCenter, widthTiles, lengthTiles, angle);
            }
            else
            {
                Vector2 center = (Vector2)transform.position + lockedAttackDirection * (lengthTiles / 2f);
                CastVineLance(center, widthTiles, lengthTiles, angle);
            }
        }
        else if (attackName == "CastPond")
        {
            if (pondPrefab != null)
            {
                GameObject pondObj = Instantiate(pondPrefab, transform.position, Quaternion.identity);
                activePond = pondObj.GetComponent<GrovewellPond>();
                if (activePond != null) activePond.Initialize(this);
            }
            lastPondTime = Time.time;
        }
    }

    private void CastVineLance(Vector2 center, float width, float length, float angle)
    {
        Vector2 size = new Vector2(width, length);
        Collider2D[] hits = Physics2D.OverlapBoxAll(center, size, angle - 90f, LayerMask.GetMask("Player"));

        foreach (var hit in hits)
        {
            if (hit.CompareTag("Player"))
            {
                PerformAttack(hit.gameObject);
            }
        }
    }

    protected override IEnumerator BossAttackRecovery(string attackName)
    {
        yield return null; // Immediately resumes the attack cooldown
    }

    // Weakness: fire on Sylvara suppresses pond healing (handled inside GrovewellPond)
}
