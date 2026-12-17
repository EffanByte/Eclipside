using UnityEngine;

public class DeathMenu : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        PlayerHealth.OnPlayerDeath += OnPlayerDeathHandler;
        gameObject.SetActive(false); // Hide death menu at start
    }

    private void OnPlayerDeathHandler()
    {
        if (GameDirector.Instance != null) return;

        Time.timeScale = 0f; // Freeze game time
        gameObject.SetActive(true); // Show death menu
    }

    private void OnDestroy()
    {
        PlayerHealth.OnPlayerDeath -= OnPlayerDeathHandler;
    }
    public void OnPauseButtonPressed()
    {
        // Logic to pause the game
        Time.timeScale = 0f; // Freeze game time
        gameObject.SetActive(true); // Show pause menu
    }

    public void OnReturnToMainMenuButtonPressed()
    {
        RunSceneTransitionState.ReturnToMainMenu();
    }
    public void OnRetryButtonPressed()
    {
        RunSceneTransitionState.RestartCurrentScene();
    }
}
