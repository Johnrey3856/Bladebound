using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseMenu : MonoBehaviour
{
    [SerializeField] private GameObject pauseMenu;

    [Tooltip("The options screen (music and sound effects volume).")]
    [SerializeField] private OptionsMenu optionsMenu;

    [Tooltip("The pause icon; hidden while the game is paused.")]
    [SerializeField] private GameObject pauseButton;

    private BackgroundMusic backgroundMusic;

    private void Start()
    {
        backgroundMusic = FindFirstObjectByType<BackgroundMusic>();

        if (pauseButton == null)
            pauseButton = GameObject.Find("Pausebutton");
    }

    // =========================================================
    // PAUSE
    // =========================================================

    public void Pause()
    {
        pauseMenu.SetActive(true);

        if (pauseButton != null)
            pauseButton.SetActive(false);

        Time.timeScale = 0f;

        if (backgroundMusic != null)
        {
            backgroundMusic.PauseMusic();
        }
    }

    // =========================================================
    // RESUME
    // =========================================================

    public void OpenOptions()
    {
        if (optionsMenu != null)
            optionsMenu.Open();
    }

    public void Resume()
    {
        if (optionsMenu != null)
            optionsMenu.Close();

        pauseMenu.SetActive(false);

        if (pauseButton != null)
            pauseButton.SetActive(true);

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