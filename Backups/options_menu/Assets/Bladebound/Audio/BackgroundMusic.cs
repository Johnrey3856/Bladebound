using UnityEngine;

public class BackgroundMusic : MonoBehaviour
{
    public static BackgroundMusic Instance;

    [Header("Music")]
    [SerializeField] private AudioClip backgroundMusic;

    [Header("Settings")]
    [SerializeField] private float volume = 0.5f;

    private AudioSource audioSource;

    private void Awake()
    {
        // Singleton
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        // Get AudioSource
        audioSource = GetComponent<AudioSource>();

        // Create AudioSource if there isn't one
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }

        // Setup AudioSource
        audioSource.clip = backgroundMusic;
        audioSource.loop = true;
        audioSource.playOnAwake = false;
        audioSource.volume = volume;
    }

    private void Start()
    {
        PlayMusic();
    }

    // =========================================================
    // PLAY
    // =========================================================

    public void PlayMusic()
    {
        if (audioSource != null &&
            backgroundMusic != null)
        {
            audioSource.Play();
        }
    }

    // =========================================================
    // STOP
    // =========================================================

    public void StopMusic()
    {
        if (audioSource != null)
        {
            audioSource.Stop();
        }
    }

    // =========================================================
    // PAUSE
    // =========================================================

    public void PauseMusic()
    {
        if (audioSource != null &&
            audioSource.isPlaying)
        {
            audioSource.Pause();
        }
    }

    // =========================================================
    // RESUME
    // =========================================================

    public void ResumeMusic()
    {
        if (audioSource != null)
        {
            audioSource.UnPause();
        }
    }

    // =========================================================
    // RESTART MUSIC
    // =========================================================

    public void RestartMusic()
    {
        if (audioSource != null)
        {
            audioSource.Stop();
            audioSource.Play();
        }
    }

    // =========================================================
    // VOLUME
    // =========================================================

    public void SetVolume(float newVolume)
    {
        volume = Mathf.Clamp01(newVolume);

        if (audioSource != null)
        {
            audioSource.volume = volume;
        }
    }
}