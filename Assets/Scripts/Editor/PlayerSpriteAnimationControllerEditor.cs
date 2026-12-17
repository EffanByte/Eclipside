using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(PlayerSpriteAnimationController))]
public class PlayerSpriteAnimationControllerEditor : Editor
{
    private SerializedProperty spriteRendererProperty;
    private SerializedProperty bodyProperty;
    private SerializedProperty playerControllerProperty;
    private SerializedProperty legacyRigRootProperty;
    private SerializedProperty hideLegacyRigRenderersProperty;
    private SerializedProperty idleSpriteProperty;
    private SerializedProperty movementSpritesProperty;
    private SerializedProperty showWeaponVisualProperty;
    private SerializedProperty weaponAnchorNameProperty;
    private SerializedProperty weaponVisualNameProperty;
    private SerializedProperty weaponVisualLocalPositionProperty;
    private SerializedProperty weaponVisualLocalScaleProperty;
    private SerializedProperty weaponSortingOrderOffsetProperty;
    private SerializedProperty framesPerSecondProperty;
    private SerializedProperty movementThresholdProperty;

    private bool editIdleSocket;

    private void OnEnable()
    {
        spriteRendererProperty = serializedObject.FindProperty("spriteRenderer");
        bodyProperty = serializedObject.FindProperty("body");
        playerControllerProperty = serializedObject.FindProperty("playerController");
        legacyRigRootProperty = serializedObject.FindProperty("legacyRigRoot");
        hideLegacyRigRenderersProperty = serializedObject.FindProperty("hideLegacyRigRenderers");
        idleSpriteProperty = serializedObject.FindProperty("idleSprite");
        movementSpritesProperty = serializedObject.FindProperty("movementSprites");
        showWeaponVisualProperty = serializedObject.FindProperty("showWeaponVisual");
        weaponAnchorNameProperty = serializedObject.FindProperty("weaponAnchorName");
        weaponVisualNameProperty = serializedObject.FindProperty("weaponVisualName");
        weaponVisualLocalPositionProperty = serializedObject.FindProperty("weaponVisualLocalPosition");
        weaponVisualLocalScaleProperty = serializedObject.FindProperty("weaponVisualLocalScale");
        weaponSortingOrderOffsetProperty = serializedObject.FindProperty("weaponSortingOrderOffset");
        framesPerSecondProperty = serializedObject.FindProperty("framesPerSecond");
        movementThresholdProperty = serializedObject.FindProperty("movementThreshold");
    }

    public override void OnInspectorGUI()
    {
        PlayerSpriteAnimationController controller = (PlayerSpriteAnimationController)target;

        serializedObject.Update();

        EditorGUILayout.PropertyField(spriteRendererProperty);
        EditorGUILayout.PropertyField(bodyProperty);
        EditorGUILayout.PropertyField(playerControllerProperty);
        EditorGUILayout.PropertyField(legacyRigRootProperty);
        EditorGUILayout.PropertyField(hideLegacyRigRenderersProperty);
        EditorGUILayout.PropertyField(idleSpriteProperty);
        EditorGUILayout.PropertyField(movementSpritesProperty, true);
        EditorGUILayout.PropertyField(showWeaponVisualProperty);
        EditorGUILayout.PropertyField(weaponAnchorNameProperty);
        EditorGUILayout.PropertyField(weaponVisualNameProperty);
        EditorGUILayout.PropertyField(weaponVisualLocalPositionProperty);
        EditorGUILayout.PropertyField(weaponVisualLocalScaleProperty);
        EditorGUILayout.PropertyField(weaponSortingOrderOffsetProperty);
        EditorGUILayout.PropertyField(framesPerSecondProperty);
        EditorGUILayout.PropertyField(movementThresholdProperty);

        serializedObject.ApplyModifiedProperties();
        serializedObject.Update();

        DrawSocketEditor(controller);

        serializedObject.ApplyModifiedProperties();
    }

    private void DrawSocketEditor(PlayerSpriteAnimationController controller)
    {
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Weapon Socket Tool", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Click the preview to place the socket. Shift-click or Shift-drag from the socket to aim the weapon rotation.", MessageType.Info);

        editIdleSocket = GUILayout.Toolbar(editIdleSocket ? 0 : 1, new[] { "Idle Socket", "Walk Frame Socket" }) == 0;

        if (!editIdleSocket && controller.MovementSpriteCount == 0)
        {
            EditorGUILayout.HelpBox("Add movement sprites to place walk-frame sockets.", MessageType.Warning);
            return;
        }

        if (!editIdleSocket)
        {
            DrawMovementFrameSelector(controller);
        }

        PlayerSpriteAnimationController.WeaponSocketPose pose = editIdleSocket
            ? controller.GetIdleWeaponSocket()
            : controller.GetMovementWeaponSocket(controller.SelectedSocketFrame);

        EditorGUI.BeginChangeCheck();
        Vector2 newPosition = EditorGUILayout.Vector2Field("Local Position", pose.localPosition);
        float newRotation = EditorGUILayout.FloatField("Rotation", pose.rotation);
        if (EditorGUI.EndChangeCheck())
        {
            pose.localPosition = newPosition;
            pose.rotation = newRotation;
            SetPose(controller, pose);
        }

        Sprite previewSprite = editIdleSocket
            ? controller.GetIdlePreviewSprite()
            : controller.GetMovementSprite(controller.SelectedSocketFrame);

        if (previewSprite == null)
        {
            EditorGUILayout.HelpBox("No sprite is available for this socket preview.", MessageType.Warning);
            return;
        }

        if (!editIdleSocket)
        {
            EditorGUILayout.LabelField("Editing Frame", $"{controller.SelectedSocketFrame + 1} / {controller.MovementSpriteCount} ({previewSprite.name})");
        }
        else
        {
            EditorGUILayout.LabelField("Editing Frame", previewSprite.name);
        }

        Rect previewRect = GUILayoutUtility.GetRect(1f, 1000f, 320f, 320f, GUILayout.ExpandWidth(true));
        DrawSpritePreview(previewSprite, pose, previewRect);
        HandlePreviewInput(controller, previewSprite, pose, previewRect);
    }

    private void DrawMovementFrameSelector(PlayerSpriteAnimationController controller)
    {
        EditorGUILayout.BeginHorizontal();

        if (GUILayout.Button("Prev"))
        {
            SetSelectedFrame(controller, controller.SelectedSocketFrame - 1);
        }

        int selectedFrame = EditorGUILayout.IntSlider("Frame", controller.SelectedSocketFrame, 0, controller.MovementSpriteCount - 1);
        if (selectedFrame != controller.SelectedSocketFrame)
        {
            SetSelectedFrame(controller, selectedFrame);
        }

        if (GUILayout.Button("Next"))
        {
            SetSelectedFrame(controller, controller.SelectedSocketFrame + 1);
        }

        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();

        if (GUILayout.Button("Save + Next"))
        {
            CopyCurrentPoseToNextFrame(controller);
        }

        if (GUILayout.Button("Copy Idle To Frame"))
        {
            Undo.RecordObject(controller, "Copy Idle Weapon Socket");
            controller.CopyIdleSocketToMovementFrame(controller.SelectedSocketFrame);
            CommitControllerChange(controller);
        }

        if (GUILayout.Button("Copy Previous"))
        {
            Undo.RecordObject(controller, "Copy Previous Weapon Socket");
            controller.CopyPreviousSocketToMovementFrame(controller.SelectedSocketFrame);
            CommitControllerChange(controller);
        }

        EditorGUILayout.EndHorizontal();
    }

    private void CopyCurrentPoseToNextFrame(PlayerSpriteAnimationController controller)
    {
        int currentFrame = controller.SelectedSocketFrame;
        int nextFrame = Mathf.Min(currentFrame + 1, controller.MovementSpriteCount - 1);

        if (nextFrame == currentFrame)
        {
            return;
        }

        Undo.RecordObject(controller, "Copy Weapon Socket To Next Frame");
        controller.SetMovementWeaponSocket(nextFrame, controller.GetMovementWeaponSocket(currentFrame));
        controller.SelectedSocketFrame = nextFrame;
        CommitControllerChange(controller);
    }

    private void DrawSpritePreview(
        Sprite sprite,
        PlayerSpriteAnimationController.WeaponSocketPose pose,
        Rect previewRect)
    {
        Rect backgroundRect = previewRect;
        EditorGUI.DrawRect(backgroundRect, new Color(0.15f, 0.15f, 0.15f, 1f));

        Rect drawRect = GetContainedRect(previewRect, sprite.rect.size);
        Rect uvRect = GetTextureUvRect(sprite);
        GUI.DrawTextureWithTexCoords(drawRect, sprite.texture, uvRect, true);

        Vector2 marker = LocalToPreviewPoint(sprite, pose.localPosition, drawRect);
        Vector2 direction = new Vector2(Mathf.Cos(pose.rotation * Mathf.Deg2Rad), -Mathf.Sin(pose.rotation * Mathf.Deg2Rad));

        Handles.BeginGUI();
        Handles.color = new Color(1f, 0.75f, 0.1f, 1f);
        Handles.DrawAAPolyLine(3f, marker, marker + (direction * 34f));
        Handles.color = Color.cyan;
        Handles.DrawAAPolyLine(2f, new Vector2(marker.x - 6f, marker.y), new Vector2(marker.x + 6f, marker.y));
        Handles.DrawAAPolyLine(2f, new Vector2(marker.x, marker.y - 6f), new Vector2(marker.x, marker.y + 6f));
        Handles.EndGUI();

        EditorGUI.LabelField(
            new Rect(previewRect.x + 8f, previewRect.y + 8f, previewRect.width - 16f, 18f),
            "Click = socket position, Shift = rotation aim",
            EditorStyles.whiteMiniLabel);
    }

    private void HandlePreviewInput(
        PlayerSpriteAnimationController controller,
        Sprite sprite,
        PlayerSpriteAnimationController.WeaponSocketPose pose,
        Rect previewRect)
    {
        Event currentEvent = Event.current;
        if ((currentEvent.type != EventType.MouseDown && currentEvent.type != EventType.MouseDrag) || currentEvent.button != 0)
        {
            return;
        }

        Rect drawRect = GetContainedRect(previewRect, sprite.rect.size);
        if (!drawRect.Contains(currentEvent.mousePosition))
        {
            return;
        }

        Undo.RecordObject(controller, "Edit Weapon Socket");

        if (currentEvent.shift)
        {
            Vector2 targetLocal = PreviewPointToLocal(sprite, currentEvent.mousePosition, drawRect);
            Vector2 delta = targetLocal - pose.localPosition;
            if (delta.sqrMagnitude > 0.0001f)
            {
                pose.rotation = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
            }
        }
        else
        {
            pose.localPosition = PreviewPointToLocal(sprite, currentEvent.mousePosition, drawRect);
        }

        SetPose(controller, pose);
        currentEvent.Use();
        Repaint();
    }

    private void SetSelectedFrame(PlayerSpriteAnimationController controller, int frame)
    {
        Undo.RecordObject(controller, "Change Weapon Socket Frame");
        controller.SelectedSocketFrame = frame;
        CommitControllerChange(controller);
    }

    private void SetPose(PlayerSpriteAnimationController controller, PlayerSpriteAnimationController.WeaponSocketPose pose)
    {
        Undo.RecordObject(controller, "Set Weapon Socket");

        if (editIdleSocket)
        {
            controller.SetIdleWeaponSocket(pose);
        }
        else
        {
            controller.SetMovementWeaponSocket(controller.SelectedSocketFrame, pose);
        }

        CommitControllerChange(controller);
    }

    private static void CommitControllerChange(PlayerSpriteAnimationController controller)
    {
        EditorUtility.SetDirty(controller);
        PrefabUtility.RecordPrefabInstancePropertyModifications(controller);
    }

    private static Rect GetContainedRect(Rect outerRect, Vector2 spriteSize)
    {
        if (spriteSize.x <= 0f || spriteSize.y <= 0f)
        {
            return outerRect;
        }

        float outerAspect = outerRect.width / outerRect.height;
        float spriteAspect = spriteSize.x / spriteSize.y;

        if (spriteAspect > outerAspect)
        {
            float height = outerRect.width / spriteAspect;
            float y = outerRect.y + ((outerRect.height - height) * 0.5f);
            return new Rect(outerRect.x, y, outerRect.width, height);
        }

        float width = outerRect.height * spriteAspect;
        float x = outerRect.x + ((outerRect.width - width) * 0.5f);
        return new Rect(x, outerRect.y, width, outerRect.height);
    }

    private static Rect GetTextureUvRect(Sprite sprite)
    {
        Rect textureRect = sprite.textureRect;
        Texture2D texture = sprite.texture;
        return new Rect(
            textureRect.x / texture.width,
            textureRect.y / texture.height,
            textureRect.width / texture.width,
            textureRect.height / texture.height);
    }

    private static Vector2 PreviewPointToLocal(Sprite sprite, Vector2 previewPoint, Rect drawRect)
    {
        float normalizedX = Mathf.InverseLerp(drawRect.xMin, drawRect.xMax, previewPoint.x);
        float normalizedYFromTop = Mathf.InverseLerp(drawRect.yMin, drawRect.yMax, previewPoint.y);

        float pixelX = normalizedX * sprite.rect.width;
        float pixelYFromBottom = (1f - normalizedYFromTop) * sprite.rect.height;

        return new Vector2(
            (pixelX - sprite.pivot.x) / sprite.pixelsPerUnit,
            (pixelYFromBottom - sprite.pivot.y) / sprite.pixelsPerUnit);
    }

    private static Vector2 LocalToPreviewPoint(Sprite sprite, Vector2 localPosition, Rect drawRect)
    {
        float pixelX = (localPosition.x * sprite.pixelsPerUnit) + sprite.pivot.x;
        float pixelYFromBottom = (localPosition.y * sprite.pixelsPerUnit) + sprite.pivot.y;

        float normalizedX = pixelX / sprite.rect.width;
        float normalizedYFromTop = 1f - (pixelYFromBottom / sprite.rect.height);

        return new Vector2(
            Mathf.Lerp(drawRect.xMin, drawRect.xMax, normalizedX),
            Mathf.Lerp(drawRect.yMin, drawRect.yMax, normalizedYFromTop));
    }
}
