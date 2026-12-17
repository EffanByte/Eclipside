using UnityEngine;

[RequireComponent(typeof(Collider2D))] // IsTrigger = True
public class BiomePortal : MonoBehaviour, IInteractable
{
    [SerializeField] private Sprite activatedSprite;
    [SerializeField] private Sprite[] ignitionFrames;
    [SerializeField] private Sprite[] openPortalFrames;
    [SerializeField] private Sprite[] combatEmberFrames;

    private bool isActivated;

    internal Sprite[] CombatEmberFrames => combatEmberFrames;

    internal void ShowActivatedSprite()
    {
        if (isActivated || activatedSprite == null || !TryGetComponent<SpriteRenderer>(out var spriteRenderer)) return;

        isActivated = true;
        spriteRenderer.sprite = activatedSprite;
        Vector2 origin = spriteRenderer.bounds.center;
        float scale = spriteRenderer.bounds.size.y / activatedSprite.bounds.size.y;
        SpriteBurst.Play("Portal Ignition", ignitionFrames, 16f, origin, scale, spriteRenderer,
            Color.white, parent: transform);
        SpriteBurst.Play("Open Portal Motes", openPortalFrames, 8f, origin, scale, spriteRenderer,
            new Color(1f, 1f, 1f, 0.85f), parent: transform, loop: true);
    }

    public void Interact(PlayerController player)
    {
        if (GameDirector.Instance == null)
        {
            return;
        }

        Debug.Log("<color=cyan>Player interacted with the biome portal.</color>");
        GameDirector.Instance.HandlePortalInteraction();
    }

    public string GetInteractionPrompt()
    {
        if (GameDirector.Instance == null)
        {
            return LocalizationManager.GetString(LocalizationManager.DefaultTable, "portal.enter", "Enter Portal");
        }

        return GameDirector.Instance.GetPortalPrompt();
    }
}
