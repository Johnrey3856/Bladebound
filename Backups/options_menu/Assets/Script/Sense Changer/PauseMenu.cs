using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseMenu : MonoBehaviour
{
    [SerializeField] private GameObject pauseMenu;

    private BackgroundMusic backgroundMusic;

    private void Start()
    {
        backgroundMusic = FindFirstObjectByType<BackgroundMusic>();
    }

    // =========================================================
    // PAUSE
    // =========================================================

    public void Pause()
    {
        pauseMenu.SetActive(true);

        Time.timeScale = 0f;

        if (backgroundMusic != null)
        {
            backgroundMusic.PauseMusic();
        }
    }

    // =========================================================
    // RESUME
    // =========================================================

    public void Resume()
    {
        pauseMenu.SetActive(false);

        Time.timeScale = 1f;

        if (backgroundMusic != null)
        {
            backgroundMusic.ResumeMusic();
        }
    }

    // =========================================================
    // HOME
    // =========================================================

    public void Home()
    {
        Time.timeScale = 1f;

        if (backgroundMusic != null)
        {
            backgroundMusic.StopMusic();
        }

        SceneManager.LoadScene("Starting menu");
    }

    // =========================================================
    // RESTART
    // =========================================================

    public void Restart()
    {
        Time.timeScale = 1f;

        if (backgroundMusic != null)
        {
            backgroundMusic.StopMusic();
        }

        SceneManager.LoadScene(
            SceneManager.GetActiveScene().buildIndex
        );
    }
}