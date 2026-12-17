using UnityEngine;
using System;
using System.Collections;

public abstract class BossBase : EnemyBase
{
    [Header("Boss Configuration")]
    public string bossName;
    public bool isElite = false; // Hard mode bosses

    [Header("Chaos Residue")]
    public int currentBossTier = 0;

    private const string ChaosAuraResource = "VFX/ChaosAura";
    private const float ChaosAuraFrameRate = 10f;
    private static Sprite[] chaosAuraFrames;
    private SpriteRenderer chaosAura;

    public virtual void ApplyBossTier(int tier)
    {
        currentBossTier = Mathf.Clamp(tier, 0, 4);
        RefreshChaosAura();
    }
    
    // --- Boss UI Event ---
    // You can subscribe to this in your UIManager to draw the big boss health bar
    public static event Action<BossBase, float, float> OnBossHealthChanged;
    public static event Action<BossBase> OnBossDefeated;

    // --- Attack System ---
    protected int currentPhase = 1;
    protected string currentAttackName = "None"; // Tracks what we are currently casting

    protected override void Start()
    {
        base.Start();
        RefreshChaosAura();
        // Initialize the UI health bar
        OnBossHealthChanged?.Invoke(this, currentHealth, stats.maxHealth);
    }

    private void RefreshChaosAura()
    {
        if (spriteRenderer == null || currentState == EnemyState.Dead) return;
        if (currentBossTier == 0)
        {
            if (chaosAura != null) chaosAura.gameObject.SetActive(false);
            return;
        }

        float strength = Mathf.InverseLerp(1, 4, currentBossTier);
        Color tint = new Color(1f, Mathf.Lerp(.68f, 1f, strength), Mathf.Lerp(.74f, 1f, strength),
            Mathf.Lerp(.58f, 1f, strength));

        if (chaosAura == null)
        {
            if (chaosAuraFrames == null)
            {
                chaosAuraFrames = Resources.LoadAll<Sprite>(ChaosAuraResource);
                Array.Sort(chaosAuraFrames, (a, b) => string.CompareOrdinal(a.name, b.name));
            }

            chaosAura = SpriteBurst.Play("Chaos Aura", chaosAuraFrames, ChaosAuraFrameRate, transform.position,
                1f, spriteRenderer, tint, transform, loop: true);
            if (chaosAura == null) return;
            chaosAura.sortingOrder = spriteRenderer.sortingOrder - 1;
        }

        // The sheet is one unit wide with its pivot on the ground ring.
        Bounds body = spriteRenderer.localBounds;
        float spread = Mathf.Lerp(1.56f, 1.76f, strength);
        chaosAura.transform.localPosition = new Vector3(body.center.x, body.min.y + body.size.y * .08f, 0f);
        chaosAura.transform.localScale = new Vector3(body.size.x * spread, body.size.y * 1.6f, 1f);
        chaosAura.color = tint;
        chaosAura.gameObject.SetActive(true);
    }

    // ---------------------------------------------------------
    // OVERRIDE HEALTH SYSTEM FOR UI
    // ---------------------------------------------------------
    public override void ReceiveDamage(DamageInfo dmg)
    {
        base.ReceiveDamage(dmg);
        
        // Notify the Boss UI
        if (currentState != EnemyState.Dead)
        {
            OnBossHealthChanged?.Invoke(this, currentHealth, stats.maxHealth);
            CheckPhaseTransitions();
        }
    }

    public override void StatusDamage(DamageInfo dmg)
    {
        base.StatusDamage(dmg);
        
        if (currentState != EnemyState.Dead)
        {
            OnBossHealthChanged?.Invoke(this, currentHealth, stats.maxHealth);
            CheckPhaseTransitions();
        }
    }

    public void Heal(float amount)
    {
        if (currentState == EnemyState.Dead) return;
        
        currentHealth += amount;
        currentHealth = Mathf.Clamp(currentHealth, 0, stats.maxHealth);
        
        OnBossHealthChanged?.Invoke(this, currentHealth, stats.maxHealth);
        StartCoroutine(statusMgr.FlashSpriteRoutine(DamageElement.True)); // Green flash or default
    }

    // ---------------------------------------------------------
    // BOSS LOGIC PIPELINE
    // ---------------------------------------------------------

    // Hook for child classes to change phases when HP drops (e.g. 70%, 40%)
    protected virtual void CheckPhaseTransitions() { }

    protected override void LogicChasing()
    {
        if (playerTarget == null || statusMgr.HasStatus(StatusType.Freeze)) return;

        float distToPlayer = Vector2.Distance(transform.position, playerTarget.position);

        // 1. Bosses decide WHICH attack to do before attacking
        if (isAttackReady && !isAttackRoutineRunning)
        {
            currentAttackName = ChooseNextAttack(distToPlayer);
            
            if (currentAttackName != "None")
            {
                ChangeState(EnemyState.Attacking);
                return;
            }
        }

        // 2. Normal Boss Movement (Kiting, Approaching)
        Vector2 dir = CalculateMovementDirection(distToPlayer);
        if(statusMgr.HasStatus(StatusType.Confusion)) dir = -dir;

        MoveTowardsTarget(dir);
        HandleSpriteRotation(dir);
    }

    // Bosses MUST implement this to decide their next move
    // Return "None" to keep moving, or a string like "VineLance" to attack
    protected abstract string ChooseNextAttack(float distanceToPlayer);

    // ---------------------------------------------------------
    // BOSS ATTACK OVERRIDES
    // ---------------------------------------------------------
    
    // We override the base Sequence to pass the 'currentAttackName' 
    // into the Windup, Execute, and Recovery functions.
    protected override IEnumerator AttackSequence()
    {
        isAttackRoutineRunning = true;
        rb.linearVelocity = Vector2.zero; 

        // 1. Windup specific to the chosen attack
        yield return StartCoroutine(BossAttackWindup(currentAttackName));

        // 2. Execute specific attack
        if (currentState != EnemyState.Dead && !statusMgr.HasStatus(StatusType.Freeze))
        {
            ExecuteBossAttack(currentAttackName);
        }

        // 3. Recovery specific to the chosen attack
        yield return StartCoroutine(BossAttackRecovery(currentAttackName));
        
        StartCoroutine(AttackCooldownRoutine());
        
        isAttackRoutineRunning = false;
        currentAttackName = "None"; // Reset
        ChangeState(EnemyState.Chasing);
    }

    // Child classes must implement these to handle their specific attack timings
    protected abstract IEnumerator BossAttackWindup(string attackName);
    protected abstract void ExecuteBossAttack(string attackName);
    protected abstract IEnumerator BossAttackRecovery(string attackName);

    // Block the old base methods so we don't accidentally use them in Boss scripts
    protected override IEnumerator AttackWindup() { yield return null; }
    protected override void ExecuteAttack() { }
    protected override IEnumerator AttackRecovery() { yield return null; }

    // ---------------------------------------------------------
    // DEATH
    // ---------------------------------------------------------
    protected override void OnDeath()
    {
        base.OnDeath();
        OnBossDefeated?.Invoke(this);
    }
}
