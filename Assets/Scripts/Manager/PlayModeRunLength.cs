#if UNITY_EDITOR
using UnityEditor;

internal static class PlayModeRunLength
{
    private const string QuickKey = "Eclipside.PlayModeQuickRun";
    private const string QuickMenu = "Tools/Eclipside/Play Mode Run/Quick (3 Biomes)";
    private const string NormalMenu = "Tools/Eclipside/Play Mode Run/Normal (6 Biomes)";

    public static bool IsQuick => SessionState.GetBool(QuickKey, false);

    [MenuItem(QuickMenu)]
    private static void SelectQuick() => SessionState.SetBool(QuickKey, true);

    [MenuItem(NormalMenu)]
    private static void SelectNormal() => SessionState.SetBool(QuickKey, false);

    [MenuItem(QuickMenu, true)]
    private static bool ValidateQuick()
    {
        Menu.SetChecked(QuickMenu, IsQuick);
        return !EditorApplication.isPlayingOrWillChangePlaymode;
    }

    [MenuItem(NormalMenu, true)]
    private static bool ValidateNormal()
    {
        Menu.SetChecked(NormalMenu, !IsQuick);
        return !EditorApplication.isPlayingOrWillChangePlaymode;
    }
}
#endif
