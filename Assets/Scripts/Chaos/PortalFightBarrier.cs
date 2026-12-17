using System.Collections;
using UnityEngine;

public class PortalFightBarrier : MonoBehaviour
{
    private const float TileSize = 0.3f;

    private float radiusTiles = 20f;
    private Vector3 center;
    private Transform playerTransform;
    private LineRenderer ringVisual;
    private Material ringMaterial;
    private bool pulseRunning;

    internal Vector2 ClampToArena(Vector2 position, float inset)
    {
        return (Vector2)center + Vector2.ClampMagnitude(position - (Vector2)center,
            Mathf.Max(0f, radiusTiles * TileSize - inset));
    }

    public static PortalFightBarrier Activate(Vector3 barrierCenter, float radiusTilesOverride = 0f,
        Sprite[] emberFrames = null)
    {
        GameObject barrierObject = new GameObject("PortalFightBarrier");
        PortalFightBarrier barrier = barrierObject.AddComponent<PortalFightBarrier>();
        barrier.Initialize(barrierCenter, radiusTilesOverride);
        barrier.AddEdgeEmbers(emberFrames);
        return barrier;
    }

    private void AddEdgeEmbers(Sprite[] frames)
    {
        if (frames == null || frames.Length == 0) return;

        const int emberCount = 10;
        float worldRadius = radiusTiles * TileSize;
        for (int i = 0; i < emberCount; i++)
        {
            float angle = (i + 0.5f) * Mathf.PI * 2f / emberCount;
            Vector2 point = (Vector2)center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * worldRadius;
            SpriteBurst.Play("Boundary Ember", frames, 8f, point, 1f, ringVisual,
                new Color(1f, 1f, 1f, 0.72f), parent: transform, loop: true, phase: i * 0.371f);
        }
    }

    private void Initialize(Vector3 barrierCenter, float radiusTilesOverride)
    {
        center = barrierCenter;
        if (radiusTilesOverride > 0f)
        {
            radiusTiles = radiusTilesOverride;
        }

        playerTransform = PlayerController.Instance != null ? PlayerController.Instance.transform : null;
        BuildRingVisual();
        Debug.Log($"<color=cyan>[Barrier] Fight boundary active: {radiusTiles} tiles around the portal.</color>");
    }

    private void BuildRingVisual()
    {
        float worldRadius = radiusTiles * TileSize;

        ringVisual = gameObject.AddComponent<LineRenderer>();
        ringVisual.useWorldSpace = true;
        ringVisual.loop = true;
        ringVisual.positionCount = 64;
        ringVisual.startWidth = 0.06f;
        ringVisual.endWidth = 0.06f;

        for (int i = 0; i < 64; i++)
        {
            float angle = (i / 64f) * Mathf.PI * 2f;
            Vector3 point = center + new Vector3(Mathf.Cos(angle) * worldRadius, Mathf.Sin(angle) * worldRadius, 0f);
            ringVisual.SetPosition(i, point);
        }

        ringMaterial = new Material(Shader.Find("Sprites/Default"));
        ringMaterial.color = new Color(0.79f, 0.26f, 0.26f, 0.35f);
        ringVisual.material = ringMaterial;
    }

    private void LateUpdate()
    {
        if (playerTransform == null)
        {
            return;
        }

        float worldRadius = radiusTiles * TileSize;
        Vector2 offset = playerTransform.position - center;

        if (offset.magnitude > worldRadius - 0.35f)
        {
            Vector2 clamped = offset.normalized * (worldRadius - 0.35f);
            playerTransform.position = new Vector3(center.x + clamped.x, center.y + clamped.y, playerTransform.position.z);

            if (!pulseRunning)
            {
                StartCoroutine(PulseRoutine());
            }
        }
    }

    private IEnumerator PulseRoutine()
    {
        pulseRunning = true;

        float elapsed = 0f;
        while (elapsed < 0.35f && ringMaterial != null)
        {
            elapsed += Time.deltaTime;
            float alpha = 0.35f + 0.45f * Mathf.PingPong(elapsed / 0.35f, 1f);
            ringMaterial.color = new Color(0.79f, 0.26f, 0.26f, alpha);
            yield return null;
        }

        if (ringMaterial != null)
        {
            ringMaterial.color = new Color(0.79f, 0.26f, 0.26f, 0.35f);
        }

        pulseRunning = false;
    }

    public void Deactivate()
    {
        Debug.Log("<color=cyan>[Barrier] Fight boundary removed.</color>");
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (ringMaterial != null)
        {
            Destroy(ringMaterial);
        }
    }
}
