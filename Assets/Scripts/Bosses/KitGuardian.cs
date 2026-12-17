using System.Collections;
using UnityEngine;

public abstract class KitGuardian : BossBase
{
    protected const float Tile = 0.3f;
    private static Material markerMaterial;
    private PortalFightBarrier arena;

    internal void SetArena(PortalFightBarrier boundary) => arena = boundary;

    protected void ConfigureStats(float health, float contact, float speed, float minRange, float maxRange)
    {
        stats = new EnemyStats
        {
            maxHealth = health,
            contactDamage = contact,
            moveSpeed = speed * Tile,
            attackCooldown = 0.5f,
            preferredRangeMin = minRange * Tile,
            preferredRangeMax = maxRange * Tile,
            aggroRadius = 42f * Tile,
        };
    }

    protected override Vector2 CalculateMovementDirection(float distance)
    {
        Vector2 aim = AimAt(playerTarget.position);
        if (distance < stats.preferredRangeMin) return -aim;
        if (distance > stats.preferredRangeMax) return aim;
        return Vector2.Perpendicular(aim) * 0.55f;
    }

    protected bool Reached(float time) => Time.time >= time;
    protected Vector2 Position => rb.position;
    protected Vector2 PlayerPosition => playerTarget != null ? (Vector2)playerTarget.position : Position;

    protected Vector2 AimAt(Vector2 target)
    {
        Vector2 direction = (target - Position).normalized;
        return direction == Vector2.zero ? Vector2.up : direction;
    }

    protected Vector2 InArena(Vector2 point, float inset = 0.22f) =>
        arena != null ? arena.ClampToArena(point, inset) : point;

    protected static Vector2 Rotated(Vector2 vector, float degrees) =>
        Quaternion.Euler(0f, 0f, degrees) * vector;

    protected static float DistanceToSegment(Vector2 point, Vector2 start, Vector2 end)
    {
        Vector2 line = end - start;
        if (line.sqrMagnitude < 0.00001f) return Vector2.Distance(point, start);
        float fraction = Mathf.Clamp01(Vector2.Dot(point - start, line) / line.sqrMagnitude);
        return Vector2.Distance(point, start + line * fraction);
    }

    protected bool HitPlayer(Vector2 origin, float damage, DamageElement element = DamageElement.Magic,
        StatusType status = StatusType.None, float statusDuration = -1f, float statusDamage = -1f)
    {
        var player = PlayerController.Instance;
        return player != null && player.ReceiveDamage(
            new DamageInfo(damage, element, AttackStyle.Environment, origin), status, statusDuration, statusDamage);
    }

    protected bool HitCircle(Vector2 origin, float radius, float damage, DamageElement element = DamageElement.Magic,
        StatusType status = StatusType.None, float statusDuration = -1f) =>
        playerTarget != null && (PlayerPosition - origin).sqrMagnitude <= radius * radius &&
        HitPlayer(origin, damage, element, status, statusDuration);

    protected bool HitCone(Vector2 origin, Vector2 aim, float radius, float halfAngle, float damage)
    {
        Vector2 offset = PlayerPosition - origin;
        return playerTarget != null && offset.sqrMagnitude <= radius * radius &&
            Vector2.Angle(aim, offset) <= halfAngle && HitPlayer(origin, damage);
    }

    protected LineRenderer Ring(Vector2 center, float radius, Color color, float duration, string label = "Guardian Ring")
    {
        var ring = MakeMarker(label, color, 48, true, duration);
        UpdateRing(ring, center, radius);
        return ring;
    }

    protected static void UpdateRing(LineRenderer ring, Vector2 center, float radius)
    {
        if (ring == null) return;
        for (int i = 0; i < ring.positionCount; i++)
        {
            float angle = i * 2f * Mathf.PI / ring.positionCount;
            ring.SetPosition(i, center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius);
        }
    }

    protected void Cone(Vector2 origin, Vector2 aim, float radius, float halfAngle, Color color, float duration)
    {
        const int steps = 18;
        var line = MakeMarker("Guardian Cone", color, steps + 2, true, duration);
        line.SetPosition(0, origin);
        for (int i = 0; i <= steps; i++)
        {
            line.SetPosition(i + 1, origin + Rotated(aim, Mathf.Lerp(-halfAngle, halfAngle, i / (float)steps)) * radius);
        }
    }

    protected void Segment(Vector2 start, Vector2 end, float halfWidth, Color color, float duration)
    {
        var line = MakeMarker("Guardian Line", color, 4, true, duration);
        Vector2 edge = Vector2.Perpendicular((end - start).normalized) * halfWidth;
        line.SetPosition(0, start + edge);
        line.SetPosition(1, end + edge);
        line.SetPosition(2, end - edge);
        line.SetPosition(3, start - edge);
    }

    protected IEnumerator GroundHazard(Vector2 center, float radius, Color color, float duration, float damagePerSecond)
    {
        var ring = Ring(center, radius, color, duration, "Guardian Hazard");
        float expires = Time.time + duration;
        float nextTick = Time.time + 1f;
        while (Time.time < expires && currentState != EnemyState.Dead)
        {
            if (damagePerSecond > 0f && Reached(nextTick))
            {
                HitCircle(center, radius, damagePerSecond);
                nextTick += 1f;
            }
            yield return null;
        }
        if (ring != null) Destroy(ring.gameObject);
    }

    protected IEnumerator Projectile(Vector2 origin, Vector2 aim, float speed, float range, float radius, float damage,
        Color color, DamageElement element = DamageElement.Magic, StatusType status = StatusType.None, float statusDuration = -1f,
        float statusDamage = -1f, bool crescent = false)
    {
        float duration = range / speed;
        var marker = MakeMarker("Guardian Projectile", color, crescent ? 13 : 24, !crescent, duration + 0.05f);
        float fired = Time.time;
        Vector2 previous = origin;
        while (Time.time - fired < duration && currentState != EnemyState.Dead)
        {
            Vector2 position = origin + aim * (speed * (Time.time - fired));
            if (crescent)
            {
                for (int i = 0; i < marker.positionCount; i++)
                    marker.SetPosition(i, position + Rotated(aim, Mathf.Lerp(-80f, 80f, i / 12f)) * radius);
            }
            else UpdateRing(marker, position, radius);

            if (playerTarget != null && DistanceToSegment(PlayerPosition, previous, position) <= radius &&
                HitPlayer(position, damage, element, status, statusDuration, statusDamage)) break;
            previous = position;
            yield return null;
        }
        if (marker != null) Destroy(marker.gameObject);
    }

    protected IEnumerator Shockwave(Vector2 origin, float startRadius, float endRadius, float duration, float damage,
        Color color, StatusType status = StatusType.None, System.Func<bool> canApplyStatus = null,
        System.Action onStatusApplied = null)
    {
        var ring = Ring(origin, startRadius, color, duration + 0.05f, "Guardian Shockwave");
        float started = Time.time;
        float previous = startRadius;
        bool hit = false;
        while (currentState != EnemyState.Dead)
        {
            float progress = Mathf.Clamp01((Time.time - started) / duration);
            float radius = Mathf.Lerp(startRadius, endRadius, progress);
            UpdateRing(ring, origin, radius);
            float distance = Vector2.Distance(PlayerPosition, origin);
            if (!hit && damage > 0f && playerTarget != null && distance >= previous - 0.12f && distance <= radius + 0.12f)
            {
                StatusType applied = canApplyStatus?.Invoke() == false ? StatusType.None : status;
                hit = HitPlayer(origin, damage, DamageElement.Magic, applied);
                if (hit && applied != StatusType.None) onStatusApplied?.Invoke();
            }
            if (progress >= 1f) break;
            previous = radius;
            yield return null;
        }
        if (ring != null) Destroy(ring.gameObject);
    }

    private LineRenderer MakeMarker(string label, Color color, int pointCount, bool loop, float duration)
    {
        if (markerMaterial == null)
            markerMaterial = new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.HideAndDontSave };

        var visual = new GameObject(label, typeof(LineRenderer));
        visual.transform.SetParent(transform);
        var line = visual.GetComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.loop = loop;
        line.positionCount = pointCount;
        line.widthMultiplier = 0.055f;
        line.startColor = line.endColor = color;
        line.sharedMaterial = markerMaterial;
        line.sortingLayerID = spriteRenderer.sortingLayerID;
        line.sortingOrder = spriteRenderer.sortingOrder + 1;
        Destroy(visual, duration);
        return line;
    }
}
