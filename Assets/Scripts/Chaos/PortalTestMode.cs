using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

#if UNITY_EDITOR
[InitializeOnLoad]
#endif
internal static class PortalTestMode
{
#if UNITY_EDITOR
    private const string EnabledKey = "Eclipside.PortalTestMode";
    private const string MenuPath = "Tools/Eclipside/Portal Test Mode";

    public static bool IsActive => Application.isPlaying && SessionState.GetBool(EnabledKey, false);

    static PortalTestMode()
    {
        EditorApplication.playModeStateChanged += ResetSaveCacheOnTransition;
    }

    private static void ResetSaveCacheOnTransition(PlayModeStateChange change)
    {
        if (SessionState.GetBool(EnabledKey, false) &&
            change is PlayModeStateChange.ExitingEditMode or PlayModeStateChange.EnteredEditMode)
        {
            SaveManager.RefreshCache();
        }
    }

    [MenuItem(MenuPath)]
    private static void Toggle()
    {
        bool enabled = !SessionState.GetBool(EnabledKey, false);
        SessionState.SetBool(EnabledKey, enabled);
        Menu.SetChecked(MenuPath, enabled);
        Debug.Log(enabled
            ? "[Portal Test Mode] Enter Play Mode from Demo or MainMenu. Use Clear Wave to advance, R to add 10 CR, or K to defeat the active guardian. Uses separate test saves."
            : "[Portal Test Mode] Disabled for the next Play Mode session.");
    }

    [MenuItem(MenuPath, true)]
    private static bool ValidateToggle()
    {
        Menu.SetChecked(MenuPath, SessionState.GetBool(EnabledKey, false));
        return !EditorApplication.isPlayingOrWillChangePlaymode;
    }
#else
    public static bool IsActive => false;
#endif
}
