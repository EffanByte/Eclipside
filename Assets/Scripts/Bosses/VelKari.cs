using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed class VelKari : BossBase
{
    private const string Mirage = "Glacial Mirage";
    private const string Shatter = "Shatter Field";
    private const string Grasp = "Frozen Grasp";
    private const float Tile = 0.3f;
    private const float MirageLifetime = 5f;
    private const float MirageDelay = 0.15f;
    private const float ShatterInnerRadius = 2.3f * Tile;
    private const float GraspMarkerRadius = 1.1f * Tile;
    private const float GraspMarkerSeparation = 1.2f * Tile;
    private const float TelegraphFade = 0.12f;
    private const float ShatterImpactFrameRate = 24f;

    [SerializeField] private float fireDamageMultiplier = 1.25f;
    [SerializeField] private Sprite[] shatterImpactFrames;
    [SerializeField] private Sprite[] chaosShatterImpactFrames;

    private static readonly Color RealTelegraph = new Color(0.44f, 0.91f, 1f);
    private static readonly Color MirageTelegraph = new Color(0.69f, 0.57f, 1f, 0.76f);
    private static Material telegraphMaterial;

    private VelKariTierPreset preset = new VelKariTierPreset();
    private readonly List<SpriteRenderer> mirages = new List<SpriteRenderer>(3);
    private readonly List<Vector2> mirageOrigins = new List<Vector2>(3);
    private readonly List<Vector2> pendingMiragePositions = new List<Vector2>(3);
    private float miragesExpire;
    private float nextMirage;
    private float nextShatter;
    private float nextGrasp;
    private Vector2 castOrigin;
    private Vector2 graspAim;

    private float ShatterOuterRadius => preset.shatterOuterRadiusTiles * Tile;

    private void Awake()
    {
        if (string.IsNullOrWhiteSpace(bossName)) bossName = "Vel’Kari, the Frozen Shade";
        stats = new EnemyStats
        {
            maxHealth = 200f,
            contactDamage = 7.5f,
            moveSpeed = 2.8f * Tile,
            attackCooldown = 0.45f,
            preferredRangeMin = 3f * Tile,
            preferredRangeMax = 7f * Tile,
            attackRange = 9f * Tile,
            aggroRadius = 18f * Tile,
        };
    }

    protected override void Start()
    {
        base.Start();
        nextMirage = Time.time + 1.2f;
    }

    public override void ApplyBossTier(int tier)
    {
        base.ApplyBossTier(tier);
        preset = ChaosResidueManager.Instance.Config.GetVelKariPreset(currentBossTier);
    }

    protected override void CheckPhaseTransitions()
    {
        float healthFraction = currentHealth / stats.maxHealth;
        currentPhase = healthFraction <= 0.30f ? 3 : healthFraction <= 0.60f ? 2 : 1;
    }

    protected override float ModifyIncomingDamage(float damage, DamageInfo hit)
    {
        return hit.element == DamageElement.Fire || statusMgr.HasStatus(StatusType.Burn)
            ? damage * fireDamageMultiplier
            : damage;
    }

    protected override string ChooseNextAttack(float distanceToPlayer)
    {
        if (distanceToPlayer > stats.attackRange) return "None";
        if (Time.time >= nextMirage && Time.time >= miragesExpire) return Mirage;
        if (Time.time >= nextShatter && distanceToPlayer <= ShatterOuterRadius) return Shatter;
        if (Time.time >= nextGrasp) return Grasp;
        return "None";
    }

    protected override IEnumerator BossAttackWindup(string attackName)
    {
        castOrigin = transform.position;
        Vector2 playerPosition = playerTarget.position;
        if (attackName == Mirage)
        {
            PrepareMiragePositions(playerPosition);
            foreach (Vector2 position in pendingMiragePositions)
            {
                DrawRing(position, 0.7f * Tile, MirageTelegraph, 0.75f);
            }
            yield return new WaitForSeconds(0.75f);
            yield break;
        }

        float windup = attackName == Shatter ? 0.90f : 0.80f;
        graspAim = playerPosition;
        DrawAttack(attackName, castOrigin, RealTelegraph, windup + TelegraphFade);

        mirageOrigins.Clear();
        if (Time.time + windup + MirageDelay < miragesExpire)
        {
            foreach (SpriteRenderer mirage in mirages)
            {
                if (mirage != null) mirageOrigins.Add(mirage.transform.position);
            }
        }

        if (mirageOrigins.Count != 0)
        {
            yield return new WaitForSeconds(MirageDelay);
            foreach (Vector2 origin in mirageOrigins)
            {
                DrawAttack(attackName, origin, MirageTelegraph, windup + TelegraphFade);
            }
            windup -= MirageDelay;
        }

        yield return new WaitForSeconds(windup);
    }

    protected override void ExecuteBossAttack(string attackName)
    {
        switch (attackName)
        {
            case Mirage:
                SpawnMirages();
                nextMirage = Time.time + preset.mirageCooldown;
                return;
            case Shatter:
                float cooldown = currentPhase >= 2 ? Mathf.Min(preset.shatterCooldown, 8.5f) : preset.shatterCooldown;
                nextShatter = Time.time + cooldown;
                PlayShatterImpact(castOrigin, false);
                break;
            case Grasp:
                nextGrasp = Time.time + preset.graspCooldown;
                break;
        }

        TryHitPlayer(attackName, castOrigin, false);
    }

    protected override IEnumerator BossAttackRecovery(string attackName)
    {
        if (attackName != Mirage && mirageOrigins.Count != 0 && !statusMgr.HasStatus(StatusType.Freeze))
        {
            yield return new WaitForSeconds(MirageDelay);
            if (currentState != EnemyState.Dead && Time.time < miragesExpire)
            {
                // Overlapping mirages from one cast share a single hit.
                bool playerHit = false;
                foreach (Vector2 origin in mirageOrigins)
                {
                    if (attackName == Shatter) PlayShatterImpact(origin, true);
                    if (!playerHit) playerHit = TryHitPlayer(attackName, origin, true);
                }
            }
        }

        yield return new WaitForSeconds(0.2f);
    }

    private void PlayShatterImpact(Vector2 origin, bool isMirage)
    {
        bool useChaosPalette = !isMirage && currentBossTier >= 3 && chaosShatterImpactFrames?.Length > 0;
        Sprite[] frames = useChaosPalette ? chaosShatterImpactFrames : shatterImpactFrames;
        Color tint = isMirage ? new Color(0.74f, 0.69f, 1f, 0.55f) : Color.white;
        SpriteBurst.Play("Shatter Field Impact", frames, ShatterImpactFrameRate, origin,
            ShatterOuterRadius, spriteRenderer, tint);
    }

    private void PrepareMiragePositions(Vector2 playerPosition)
    {
        pendingMiragePositions.Clear();
        int count = Mathf.Clamp(Mathf.Max(preset.mirageCount, currentPhase >= 3 ? 3 : 2), 2, 3);
        Vector2 direction = (playerPosition - castOrigin).normalized;
        if (direction == Vector2.zero) direction = Vector2.up;
        for (int i = 0; i < count; i++)
        {
            float angle = i == 0 ? 90f : i == 1 ? -90f : 180f;
            Vector2 offset = (Vector2)(Quaternion.Euler(0f, 0f, angle) * direction) * (3f * Tile);
            pendingMiragePositions.Add(castOrigin + offset);
        }
    }

    private void SpawnMirages()
    {
        mirages.Clear();
        miragesExpire = Time.time + MirageLifetime;
        foreach (Vector2 position in pendingMiragePositions)
        {
            // Even a player who moves into the tell cannot be overlapped by the spawn.
            if (playerTarget != null && Vector2.Distance(position, playerTarget.position) < 1.5f * Tile) continue;

            GameObject ghost = new GameObject("Glacial Mirage", typeof(SpriteRenderer));
            ghost.transform.SetPositionAndRotation(position, spriteRenderer.transform.rotation);
            ghost.transform.localScale = spriteRenderer.transform.lossyScale;
            SpriteRenderer image = ghost.GetComponent<SpriteRenderer>();
            image.sprite = spriteRenderer.sprite;
            image.flipX = spriteRenderer.flipX;
            image.sharedMaterial = spriteRenderer.sharedMaterial;
            image.sortingLayerID = spriteRenderer.sortingLayerID;
            image.sortingOrder = spriteRenderer.sortingOrder - 1;
            image.color = new Color(0.51f, 0.68f, 1f, 0.58f);
            mirages.Add(image);
            Destroy(ghost, MirageLifetime);
        }
    }

    protected override void OnDeath()
    {
        ClearMirages();
        base.OnDeath();
    }

    private void OnDestroy() => ClearMirages();

    private void ClearMirages()
    {
        foreach (SpriteRenderer mirage in mirages)
        {
            if (mirage != null) Destroy(mirage.gameObject);
        }
        mirages.Clear();
    }

    private bool TryHitPlayer(string attackName, Vector2 origin, bool isMirage)
    {
        PlayerController player = PlayerController.Instance;
        if (player == null || player.IsDead) return false;

        Vector2 playerPosition = player.transform.position;
        StatusType status = StatusType.None;
        float damage;
        if (attackName == Shatter)
        {
            float distance = Vector2.Distance(playerPosition, origin);
            if (distance > ShatterOuterRadius) return false;
            bool centerHit = distance <= ShatterInnerRadius;
            damage = centerHit ? 15f : 10f;
            if (!centerHit && !isMirage) status = StatusType.Freeze;
        }
        else
        {
            GetGraspMarkers(origin, out Vector2 first, out Vector2 second);
            if (Vector2.Distance(playerPosition, first) > GraspMarkerRadius &&
                Vector2.Distance(playerPosition, second) > GraspMarkerRadius) return false;
            damage = 7.5f;
            if (!isMirage) status = StatusType.Root;
        }

        if (isMirage)
        {
            damage *= currentPhase >= 2 ? 0.65f : Mathf.Min(preset.mirageDamageMultiplier, 0.65f);
        }

        player.ReceiveDamage(new DamageInfo(damage, DamageElement.Ice, AttackStyle.Environment, origin), status);
        return true;
    }

    private void GetGraspMarkers(Vector2 origin, out Vector2 first, out Vector2 second)
    {
        Vector2 direction = (graspAim - origin).normalized;
        if (direction == Vector2.zero) direction = Vector2.up;
        Vector2 center = origin == castOrigin ? graspAim : graspAim - direction * (2f * Tile);
        Vector2 lateral = new Vector2(-direction.y, direction.x) * (GraspMarkerSeparation / 2f);
        first = center + lateral;
        second = center - lateral;
    }

    private void DrawAttack(string attackName, Vector2 origin, Color color, float duration)
    {
        if (attackName == Shatter)
        {
            DrawRing(origin, ShatterInnerRadius, color, duration);
            DrawRing(origin, ShatterOuterRadius, color, duration);
            return;
        }

        GetGraspMarkers(origin, out Vector2 first, out Vector2 second);
        DrawRing(first, GraspMarkerRadius, color, duration);
        DrawRing(second, GraspMarkerRadius, color, duration);
    }

    private void DrawRing(Vector2 center, float radius, Color color, float duration)
    {
        const int segments = 48;
        if (telegraphMaterial == null)
        {
            telegraphMaterial = new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.HideAndDontSave };
        }

        GameObject marker = new GameObject("Ice Telegraph", typeof(LineRenderer));
        marker.transform.SetParent(transform);
        LineRenderer line = marker.GetComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.loop = true;
        line.positionCount = segments;
        line.startWidth = line.endWidth = 0.045f;
        line.startColor = line.endColor = color;
        line.sharedMaterial = telegraphMaterial;
        line.sortingLayerID = spriteRenderer.sortingLayerID;
        line.sortingOrder = spriteRenderer.sortingOrder + 1;
        for (int i = 0; i < segments; i++)
        {
            float angle = i * Mathf.PI * 2f / segments;
            line.SetPosition(i, center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius);
        }
        Destroy(marker, duration);
    }
}
