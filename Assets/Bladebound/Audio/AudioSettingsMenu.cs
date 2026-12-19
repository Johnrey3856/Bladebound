using UnityEngine;

public class MusicManager : MonoBehaviour
{
    public static MusicManager Instance;

    [Header("Music Audio Source")]
    [SerializeField] private AudioSource musicSource;

    [Header("Background Music")]
    [SerializeField] private AudioClip backgroundMusic;

    [Header("Music Settings")]
    [SerializeField, Range(0f, 1f)] private float musicVolume = 0.5f;

    private void Awake()
    {
        // Singleton
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        // Make sure AudioSource is configured
        musicSource.playOnAwake = false;
        musicSource.loop = true;

        // Load saved volume
        musicVolume = PlayerPrefs.GetFloat("MusicVolume", musicVolume);

        musicSource.volume = musicVolume;
    }

    private void Start()
    {
        PlayMusic();
    }

    public void PlayMusic()
    {
        if (backgroundMusic == null)
        {
            Debug.LogWarning("MusicManager: No background music assigned!");
            return;
        }

        musicSource.clip = backgroundMusic;
        musicSource.Play();
    }

    public void StopMusic()
    {
        musicSource.Stop();
    }

    public void PauseMusic()
    {
        musicSource.Pause();
    }

    public void ResumeMusic()
    {
        musicSource.UnPause();
    }

    // =========================================================
    // MUSIC SLIDER
    // =========================================================

    public void SetMusicVolume(float volume)
    {
        musicVolume = volume;
        musicSource.volume = volume;

        PlayerPrefs.SetFloat("MusicVolume", volume);
        PlayerPrefs.Save();
    }

    public float GetMusicVolume()
    {
        return musicVolume;
    }

    // =========================================================
    // RESTART MUSIC
    // =========================================================

    public void RestartMusic()
    {
        musicSource.Stop();
        musicSource.time = 0f;
        musicSource.Play();
    }
}