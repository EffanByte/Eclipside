---
name: unity-ui-implementation
description: Implement or repair Eclipside runtime UI in Unity scenes, prefabs, and C# controllers.
---

# Unity UI Implementation

Trace the target scene or prefab and its serialized references into the owning controller. Use the UI system already in use on that screen. For uGUI navigation, inspect `Assets/Scripts/UI/UINavigationUtility.cs` and the target controller before adding focus logic. Check how the screen obtains data and participates in input and pause handling.

Preserve serialized field bindings, prefab overrides, and UnityEvent listeners. When renaming a serialized field, preserve its old data with `FormerlySerializedAs` where appropriate. For re-openable screens, keep listener subscription and cleanup balanced. When replacing a selected element, restore focus to a valid interactive element using the screen's established lifecycle.

Verify the normal scene entry point, repeated open and close, relevant input devices, and at least the supported layout extremes affected by the change. Report runtime checks separately from source inspection.
