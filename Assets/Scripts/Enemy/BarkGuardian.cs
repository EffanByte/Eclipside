using System;
using UnityEngine;
using System.Collections;

[RequireComponent(typeof(LineRenderer))] // Ensure LineRenderer exists
public class BarkGuardian : EnemyBase
{
    [Header("Bark Guardian Settings")]
    public bool isElite = false;
    
    // --- LineRenderer Telegraph ---
    private LineRenderer telegraphLine;
    private Material telegraphMaterial;
    [SerializeField] private float arcAngle = 120f;
    private const int TelegraphSegments = 20;
    private const float SlamFrameRate = 16f;
    // The impact sheet is imported at 42 pixels/unit to match its 42-pixel shockwave radius.
    private static Sprite[] slamFrames;
    private float currentFacingDirectionX = 1f;
    private Vector3 slamOrigin;
    private Vector2 slamDirection;

    protected override void Start()
    {
        if (isElite) ApplyEliteStats();
        
        telegraphLine = GetComponent<LineRenderer>();
        telegraphLine.positionCount = 0; // Hide initially
        telegraphLine.useWorldSpace = true;
        telegraphLine.loop = true; // Connect the last point back to the center
        
        // Setup LineRenderer visuals (You can also do this in Inspector)
        telegraphLine.startWidth = 0.05f;
        telegraphLine.endWidth = 0.05f;
        telegraphMaterial = new Material(Shader.Find("Sprites/Default"));
        telegraphLine.sharedMaterial = telegraphMaterial;
        telegraphLine.startColor = new Color(1f, 0f, 0f, 0.5f); // Semi-transparent Red
        telegraphLine.endColor = new Color(1f, 0f, 0f, 0.5f);
        
        base.Start();
    }

    private void ApplyEliteStats()
    {
        stats.maxHealth = 70f;
        stats.contactDamage = 10f; 
        stats.damage = 17.5f;      
        stats.moveSpeed = 2.0f;
        stats.attackCooldown = 3.5f;
    }

    protected override void HandleSpriteRotation(Vector2 direction)
    {
        if (currentState == EnemyState.Attacking || isAttackRoutineRunning) return;

        if (direction != Vector2.zero)
        {
            if (!Mathf.Approximately(direction.x, 0f))
                currentFacingDirectionX = Mathf.Sign(direction.x);

            if (movementType == MovementType.Flip)
            {
                spriteRenderer.flipX = currentFacingDirectionX < 0; 
            }
            else if (movementType == MovementType.Rotate)
            {
                float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
                transform.rotation = Quaternion.AngleAxis(angle, Vector3.forward);
            }
        }
    }

    protected override float ModifyIncomingDamage(float currentCalculatedDamage, DamageInfo dmg)
    {
        float playerRelativeX = dmg.sourcePosition.x - transform.position.x;
        float playerDirX = playerRelativeX > 0 ? 1f : -1f;

        bool hitFromFront = (currentFacingDirectionX == playerDirX);

        if (hitFromFront)
        {
            float reduction = isElite ? 0.4f : 0.5f; 
            return currentCalculatedDamage * reduction;
        }

        return currentCalculatedDamage;
    }

    // ---------------------------------------------------------
    // ATTACK PIPELINE & TELEGRAPH
    // ---------------------------------------------------------

    protected override IEnumerator AttackWindup()
    {
        rb.linearVelocity = Vector2.zero;
        slamOrigin = transform.position;
        slamDirection = playerTarget != null ? ((Vector2)(playerTarget.position - slamOrigin)).normalized : Vector2.zero;
        if (slamDirection == Vector2.zero) slamDirection = Vector2.right * currentFacingDirectionX;
        if (!Mathf.Approximately(slamDirection.x, 0f))
        {
            currentFacingDirectionX = Mathf.Sign(slamDirection.x);
            if (movementType == MovementType.Flip) spriteRenderer.flipX = currentFacingDirectionX < 0f;
        }
        if (anim != null) anim.SetTrigger("Attack");

        // 1. Draw the Telegraph
        DrawAttackTelegraph();

        // 2. Wait for windup
        yield return new WaitForSeconds(stats.attackWindup);

        // 3. Hide Telegraph right before impact
        telegraphLine.positionCount = 0;
    }

    private void DrawAttackTelegraph()
    {
        telegraphLine.positionCount = TelegraphSegments + 2;
        telegraphLine.SetPosition(0, slamOrigin);
        float startAngle = Mathf.Atan2(slamDirection.y, slamDirection.x) - arcAngle * Mathf.Deg2Rad * .5f;
        float step = arcAngle * Mathf.Deg2Rad / TelegraphSegments;
        for (int i = 0; i <= TelegraphSegments; i++)
        {
            float angle = startAngle + step * i;
            Vector3 offset = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * stats.attackRange;
            telegraphLine.SetPosition(i + 1, slamOrigin + offset);
        }
    }

    protected override void ExecuteAttack()
    {
        if (currentState != EnemyState.Attacking) return;
        if (slamFrames == null)
        {
            slamFrames = Resources.LoadAll<Sprite>("VFX/BarkGuardianSlam");
            Array.Sort(slamFrames, (a, b) => string.CompareOrdinal(a.name, b.name));
        }
        var impact = SpriteBurst.Play("Bark Guardian Slam", slamFrames, SlamFrameRate, slamOrigin,
            stats.attackRange, spriteRenderer, Color.white);
        if (impact != null)
            impact.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(slamDirection.y, slamDirection.x) * Mathf.Rad2Deg);

        if (playerTarget == null) return;
        Vector2 offset = playerTarget.position - slamOrigin;
        if (offset.sqrMagnitude <= stats.attackRange * stats.attackRange &&
            Vector2.Angle(slamDirection, offset) <= arcAngle * .5f)
            PerformAttack(playerTarget.gameObject);
    }

    protected override IEnumerator AttackRecovery()
    {
        yield return new WaitForSeconds(0.2f);
        if (currentState == EnemyState.Attacking) ChangeState(EnemyState.Chasing);
    }

    public override void ForceStun(float duration)
    {
        if (telegraphLine != null) telegraphLine.positionCount = 0;
        base.ForceStun(duration);
    }

    private void OnDestroy()
    {
        if (telegraphMaterial != null) Destroy(telegraphMaterial);
    }
}
