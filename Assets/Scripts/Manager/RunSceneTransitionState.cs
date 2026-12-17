using UnityEngine;
using UnityEngine.SceneManagement;

public enum RunMode
{
    Normal,
    Quick
}

public static class RunSceneTransitionState
{
    internal static bool IsChangingScene { get; private set; }
    public static bool HasActiveRun { get; private set; }
    public static RunMode Mode { get; private set; } = RunMode.Normal;
    public static int CurrentBiomeIndex { get; private set; }
    public static float CurrentDifficultyValue { get; private set; } = 1f;
    public static float CurrentRunTimeSeconds { get; private set; }

    public static void BeginNewRun(RunMode mode = RunMode.Normal)
    {
        PlayerController.Instance?.ClearPermanentItems();
        Mode = mode;
        HasActiveRun = true;
        CurrentBiomeIndex = 0;
        CurrentDifficultyValue = 1f;
        CurrentRunTimeSeconds = 0f;
    }

    public static void SetBiomeState(int biomeIndex, float difficultyValue, float runTimeSeconds = 0f)
    {
        HasActiveRun = true;
        CurrentBiomeIndex = Mathf.Max(0, biomeIndex);
        CurrentDifficultyValue = Mathf.Max(1f, difficultyValue);
        CurrentRunTimeSeconds = Mathf.Max(0f, runTimeSeconds);
    }

    public static void Clear()
    {
        PlayerController.Instance?.ClearPermanentItems();
        HasActiveRun = false;
        CurrentBiomeIndex = 0;
        CurrentDifficultyValue = 1f;
        CurrentRunTimeSeconds = 0f;
    }

    public static void RestartCurrentScene() =>
        ChangeScene(SceneManager.GetActiveScene().name, restartRun: true);

    public static void ReturnToMainMenu() => ChangeScene("MainMenu", restartRun: false);

    private static async void ChangeScene(string scene, bool restartRun)
    {
        if (IsChangingScene) return;

        IsChangingScene = true;
        RunMode mode = Mode;
        try
        {
            Clear();
            if (PlayerController.Instance != null)
            {
                Object.Destroy(PlayerController.Instance.gameObject);
                // Let the persistent player finish teardown before the new scene creates its player.
                await Awaitable.NextFrameAsync();
            }

            if (restartRun) BeginNewRun(mode);
            await SceneManager.LoadSceneAsync(scene);
        }
        finally
        {
            Time.timeScale = 1f;
            IsChangingScene = false;
        }
    }
}
