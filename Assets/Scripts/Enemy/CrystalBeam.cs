using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class CrystalBeam : MonoBehaviour
{
    private LineRenderer lineRenderer;
    private PolygonCollider2D polyCollider;

    private float damage;
    
    // GDD: "Can damage at most once per cast"
    private bool hasHitPlayer = false; 

    private void Awake()
    {
        lineRenderer = GetComponent<LineRenderer>();
        lineRenderer.useWorldSpace = true;
        lineRenderer.alignment = LineAlignment.TransformZ;

        // Dynamically add the 2D Collider we will shape later
        polyCollider = gameObject.AddComponent<PolygonCollider2D>();
        polyCollider.isTrigger = true;
        polyCollider.enabled = false;
    }

    public void FireBeam(Vector3 startPos, Vector2 dir, float beamWidth, float dmg, float dur)
    {
        damage = dmg;
        Destroy(gameObject, dur);

        const float maxRange = 30f;
        Vector2 direction = dir.normalized;
        LayerMask wallMask = LayerMask.GetMask("Environment", "Wall");
        RaycastHit2D hit = Physics2D.Raycast(startPos, direction, maxRange, wallMask);
        Vector2 start = startPos;
        Vector2 end = hit.collider != null ? hit.point : start + direction * maxRange;
        if ((end - start).sqrMagnitude < 0.000001f || beamWidth <= 0f)
        {
            Cancel();
            return;
        }

        lineRenderer.startWidth = beamWidth;
        lineRenderer.endWidth = beamWidth;
        lineRenderer.positionCount = 2;
        lineRenderer.SetPosition(0, startPos);
        lineRenderer.SetPosition(1, new Vector3(end.x, end.y, startPos.z));

        // The beam is a rectangle in the XY plane, so its hitbox can be built from its endpoints.
        Vector2 halfWidth = Vector2.Perpendicular(direction) * (beamWidth * 0.5f);
        polyCollider.SetPath(0, new Vector2[]
        {
            transform.InverseTransformPoint(start + halfWidth),
            transform.InverseTransformPoint(end + halfWidth),
            transform.InverseTransformPoint(end - halfWidth),
            transform.InverseTransformPoint(start - halfWidth)
        });
        polyCollider.enabled = true;
    }

    internal void Cancel()
    {
        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    // ---------------------------------------------------------
    // 2D COLLISION DETECTION
    // ---------------------------------------------------------
    private void OnTriggerStay2D(Collider2D collision)
    {
        // We use OnTriggerStay2D in case the player was already standing 
        // inside the area when the collider was enabled.
        if (!hasHitPlayer && collision.CompareTag("Player") && collision.TryGetComponent<PlayerController>(out var player))
        {
            hasHitPlayer = true;
            var info = new DamageInfo(damage, DamageElement.Magic, AttackStyle.Ranged, lineRenderer.GetPosition(0), 0f);
            player.ReceiveDamage(info);
        }
    }
}
