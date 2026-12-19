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

        // In the levels a SoundManager sits on this same object and plays every sound
        // effect on the AudioSource it already has. The music therefore gets its OWN
        // AudioSource, so the Music and SFX volumes can be set independently
        // (and nothing resets the music's volume or loop setting any more).
        if (GetComponent<SoundManager>() != null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
        else
        {
            // Get AudioSource, or create one if there isn't one
            audioSource = GetComponent<AudioSource>();

            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
            }
        }

        // Setup AudioSource
        audioSource.clip = backgroundMusic;
        audioSource.loop = true;
        audioSource.playOnAwake = false;
        // the music volume is the saved Music setting
        volume = GameAudio.MusicVolume;
        audioSource.volume = volume;

        GameAudio.Changed += OnAudioSettingsChanged;
    }

    private void OnDestroy()
    {
        GameAudio.Changed -= OnAudioSettingsChanged;
    }

    private void OnAudioSettingsChanged()
    {
        SetVolume(GameAudio.MusicVolume);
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