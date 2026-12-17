using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(SpriteRenderer))]
public class PlayerSpriteAnimationController : MonoBehaviour
{
    [System.Serializable]
    public struct WeaponSocketPose
    {
        public Vector2 localPosition;
        public float rotation;
    }

    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Rigidbody2D body;
    [SerializeField] private PlayerController playerController;
    [SerializeField] private Transform legacyRigRoot;
    [SerializeField] private bool hideLegacyRigRenderers = true;
    [SerializeField] private Sprite idleSprite;
    [SerializeField] private Sprite[] movementSprites;
    [SerializeField] private bool showWeaponVisual;
    [SerializeField] private string weaponAnchorName = "SpriteWeaponAnchor";
    [SerializeField] private string weaponVisualName = "SpriteWeaponVisual";
    [SerializeField] private WeaponSocketPose idleWeaponSocket = new WeaponSocketPose
    {
        localPosition = new Vector2(2.55f, 2.95f),
        rotation = -90f
    };
    [SerializeField] private WeaponSocketPose[] movementWeaponSockets;
    [SerializeField] private Vector3 weaponVisualLocalPosition = new Vector3(0.055f, 0.085f, 0f);
    [SerializeField] private Vector3 weaponVisualLocalScale = new Vector3(7.5f, 7.5f, 1f);
    [SerializeField] private int weaponSortingOrderOffset = 1;
    [SerializeField, Min(1f)] private float framesPerSecond = 12f;
    [SerializeField, Min(0f)] private float movementThreshold = 0.05f;
    [SerializeField, HideInInspector] private int selectedSocketFrame;

    private float animationTime;
    private bool legacyRigHidden;
    private Transform weaponAnchor;
    private Transform weaponVisualTransform;
    private SpriteRenderer weaponRenderer;
    private WeaponData displayedWeapon;

    public int MovementSpriteCount => movementSprites != null ? movementSprites.Length : 0;
    public int SelectedSocketFrame
    {
        get => selectedSocketFrame;
        set => selectedSocketFrame = Mathf.Clamp(value, 0, Mathf.Max(0, MovementSpriteCount - 1));
    }

    private void Reset()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        body = GetComponent<Rigidbody2D>();
        playerController = GetComponent<PlayerController>();
        EnsureSocketArraySize();
    }

    private void OnValidate()
    {
        EnsureSocketArraySize();
        ApplyDefaultWeaponSettingsIfUnset();
    }

    private void Awake()
    {
        EnsureReferences();
        EnsureSocketArraySize();
        ApplyDefaultWeaponSettingsIfUnset();
        HideLegacyRigIfNeeded();
        ApplyIdleSprite();
        UpdateWeaponVisual();
        ApplyWeaponPose(-1);
    }

    private void OnEnable()
    {
        EnsureSocketArraySize();
        animationTime = 0f;
        ApplyIdleSprite();
        UpdateWeaponVisual();
        ApplyWeaponPose(-1);
    }

    private void LateUpdate()
    {
        EnsureReferences();
        EnsureSocketArraySize();

        if (spriteRenderer == null)
        {
            return;
        }

        UpdateWeaponVisual();

        if (movementSprites == null || movementSprites.Length == 0)
        {
            ApplyIdleSprite();
            ApplyWeaponPose(-1);
            return;
        }

        Vector2 velocity = body != null ? body.linearVelocity : Vector2.zero;
        float thresholdSquared = movementThreshold * movementThreshold;

        if (velocity.sqrMagnitude <= thresholdSquared)
        {
            animationTime = 0f;
            ApplyIdleSprite();
            ApplyWeaponPose(-1);
            return;
        }

        animationTime += Time.deltaTime * framesPerSecond;
        int frameIndex = Mathf.FloorToInt(animationTime) % movementSprites.Length;
        Sprite frame = movementSprites[frameIndex] != null ? movementSprites[frameIndex] : GetFallbackSprite();

        if (frame != null && spriteRenderer.sprite != frame)
        {
            spriteRenderer.sprite = frame;
        }

        ApplyWeaponPose(frameIndex);
    }

    public Sprite GetIdlePreviewSprite()
    {
        return GetFallbackSprite();
    }

    public Sprite GetMovementSprite(int index)
    {
        if (movementSprites == null || index < 0 || index >= movementSprites.Length)
        {
            return null;
        }

        return movementSprites[index];
    }

    public WeaponSocketPose GetIdleWeaponSocket()
    {
        return idleWeaponSocket;
    }

    public void SetIdleWeaponSocket(WeaponSocketPose pose)
    {
        idleWeaponSocket = pose;
    }

    public WeaponSocketPose GetMovementWeaponSocket(int index)
    {
        EnsureSocketArraySize();

        if (movementWeaponSockets == null || index < 0 || index >= movementWeaponSockets.Length)
        {
            return idleWeaponSocket;
        }

        return movementWeaponSockets[index];
    }

    public void SetMovementWeaponSocket(int index, WeaponSocketPose pose)
    {
        EnsureSocketArraySize();

        if (movementWeaponSockets == null || index < 0 || index >= movementWeaponSockets.Length)
        {
            return;
        }

        movementWeaponSockets[index] = pose;
    }

    public void CopyIdleSocketToMovementFrame(int index)
    {
        SetMovementWeaponSocket(index, idleWeaponSocket);
    }

    public void CopyPreviousSocketToMovementFrame(int index)
    {
        if (index <= 0)
        {
            CopyIdleSocketToMovementFrame(index);
            return;
        }

        SetMovementWeaponSocket(index, GetMovementWeaponSocket(index - 1));
    }

    private void EnsureReferences()
    {
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        if (body == null)
        {
            body = GetComponent<Rigidbody2D>();
        }

        if (playerController == null)
        {
            playerController = GetComponent<PlayerController>();
        }
    }

    private void EnsureSocketArraySize()
    {
        int targetLength = movementSprites != null ? movementSprites.Length : 0;
        selectedSocketFrame = Mathf.Clamp(selectedSocketFrame, 0, Mathf.Max(0, targetLength - 1));

        if (movementWeaponSockets != null && movementWeaponSockets.Length == targetLength)
        {
            return;
        }

        WeaponSocketPose[] resized = new WeaponSocketPose[targetLength];
        for (int i = 0; i < targetLength; i++)
        {
            if (movementWeaponSockets != null && i < movementWeaponSockets.Length)
            {
                resized[i] = movementWeaponSockets[i];
            }
            else if (i > 0)
            {
                resized[i] = resized[i - 1];
            }
            else
            {
                resized[i] = idleWeaponSocket;
            }
        }

        movementWeaponSockets = resized;
    }

    private void HideLegacyRigIfNeeded()
    {
        if (legacyRigHidden || !hideLegacyRigRenderers || legacyRigRoot == null)
        {
            return;
        }

        foreach (Renderer renderer in legacyRigRoot.GetComponentsInChildren<Renderer>(true))
        {
            renderer.enabled = false;
        }

        legacyRigHidden = true;
    }

    private void ApplyIdleSprite()
    {
        if (spriteRenderer == null)
        {
            return;
        }

        Sprite target = GetFallbackSprite();
        if (target != null && spriteRenderer.sprite != target)
        {
            spriteRenderer.sprite = target;
        }
    }

    private Sprite GetFallbackSprite()
    {
        if (idleSprite != null)
        {
            return idleSprite;
        }

        if (movementSprites == null)
        {
            return null;
        }

        for (int i = 0; i < movementSprites.Length; i++)
        {
            if (movementSprites[i] != null)
            {
                return movementSprites[i];
            }
        }

        return null;
    }

    private void EnsureWeaponVisual()
    {
        if (weaponAnchor == null)
        {
            Transform existingAnchor = transform.Find(weaponAnchorName);
            if (existingAnchor != null)
            {
                weaponAnchor = existingAnchor;
            }
            else
            {
                GameObject anchorObject = new GameObject(weaponAnchorName);
                weaponAnchor = anchorObject.transform;
                weaponAnchor.SetParent(transform, false);
            }
        }

        if (weaponVisualTransform == null)
        {
            Transform existingVisual = weaponAnchor.Find(weaponVisualName);
            if (existingVisual != null)
            {
                weaponVisualTransform = existingVisual;
            }
            else
            {
                GameObject visualObject = new GameObject(weaponVisualName);
                weaponVisualTransform = visualObject.transform;
                weaponVisualTransform.SetParent(weaponAnchor, false);
            }
        }

        if (weaponRenderer == null && weaponVisualTransform != null)
        {
            weaponRenderer = weaponVisualTransform.GetComponent<SpriteRenderer>();
            if (weaponRenderer == null)
            {
                weaponRenderer = weaponVisualTransform.gameObject.AddComponent<SpriteRenderer>();
            }
        }

        if (weaponRenderer != null && spriteRenderer != null)
        {
            weaponRenderer.sortingLayerID = spriteRenderer.sortingLayerID;
            weaponRenderer.sortingOrder = spriteRenderer.sortingOrder + weaponSortingOrderOffset;
            weaponRenderer.sharedMaterial = spriteRenderer.sharedMaterial;
        }

        if (weaponVisualTransform != null)
        {
            weaponVisualTransform.localPosition = weaponVisualLocalPosition;
            weaponVisualTransform.localRotation = Quaternion.identity;
            weaponVisualTransform.localScale = weaponVisualLocalScale;
        }
    }

    private void ApplyDefaultWeaponSettingsIfUnset()
    {
        if (string.IsNullOrWhiteSpace(weaponAnchorName))
        {
            weaponAnchorName = "SpriteWeaponAnchor";
        }

        if (string.IsNullOrWhiteSpace(weaponVisualName))
        {
            weaponVisualName = "SpriteWeaponVisual";
        }

        if (weaponVisualLocalPosition == Vector3.zero)
        {
            weaponVisualLocalPosition = new Vector3(0.055f, 0.085f, 0f);
        }

        if (weaponVisualLocalScale == Vector3.zero)
        {
            weaponVisualLocalScale = new Vector3(7.5f, 7.5f, 1f);
        }

        if (weaponSortingOrderOffset == 0)
        {
            weaponSortingOrderOffset = 1;
        }
    }

    private void UpdateWeaponVisual()
    {
        if (!showWeaponVisual)
        {
            if (weaponRenderer != null)
            {
                weaponRenderer.enabled = false;
                displayedWeapon = null;
            }

            return;
        }

        EnsureWeaponVisual();

        if (weaponRenderer == null)
        {
            return;
        }

        WeaponData currentWeapon = playerController != null ? playerController.currentWeapon : null;
        if (currentWeapon == displayedWeapon)
        {
            return;
        }

        displayedWeapon = currentWeapon;

        if (displayedWeapon == null || displayedWeapon.icon == null)
        {
            weaponRenderer.enabled = false;
            return;
        }

        weaponRenderer.enabled = true;
        weaponRenderer.sprite = displayedWeapon.icon;
        weaponRenderer.color = Color.white;
    }

    private void ApplyWeaponPose(int frameIndex)
    {
        if (weaponAnchor == null)
        {
            return;
        }

        WeaponSocketPose pose = frameIndex >= 0 ? GetMovementWeaponSocket(frameIndex) : idleWeaponSocket;
        weaponAnchor.localPosition = new Vector3(pose.localPosition.x, pose.localPosition.y, 0f);
        weaponAnchor.localRotation = Quaternion.Euler(0f, 0f, pose.rotation);
    }
}
