using UnityEngine;

public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance;

    // =========================================================
    // AUDIO SOURCE
    // =========================================================

    [Header("Audio Source")]
    [SerializeField] private AudioSource audioSource;


    // =========================================================
    // PLAYER SOUNDS
    // =========================================================

    [Header("Player Sounds")]
    [SerializeField] private AudioClip attack1;
    [SerializeField] private AudioClip attack2;
    [SerializeField] private AudioClip attack3;
    [SerializeField] private AudioClip jump;
    [SerializeField] private AudioClip doubleJump;
    [SerializeField] private AudioClip dash;
    [SerializeField] private AudioClip hurt;
    [SerializeField] private AudioClip death;
    [SerializeField] private AudioClip footstep;
    [SerializeField] private AudioClip heal;


    // =========================================================
    // UI SOUNDS
    // =========================================================

    [Header("UI Sounds")]
    [SerializeField] private AudioClip buttonClick;
    [SerializeField] private AudioClip buttonHover;
    [SerializeField] private AudioClip restart;
    [SerializeField] private AudioClip quit;


    // =========================================================
    // AWAKE
    // =========================================================

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        GameAudio.Changed += ApplySfxVolume;
    }


    // =========================================================
    // START
    // =========================================================

    private void OnDestroy()
    {
        GameAudio.Changed -= ApplySfxVolume;
    }

    // Every sound effect is played through this one AudioSource, so its
    // volume IS the SFX volume.
    private void ApplySfxVolume()
    {
        if (audioSource != null)
            audioSource.volume = GameAudio.SfxVolume;
    }

    private void Start()
    {
        if (audioSource == null)
        {
            audioSource =
                GetComponent<AudioSource>();
        }


        if (audioSource != null)
        {
            audioSource.playOnAwake = false;
            audioSource.loop = false;
            audioSource.volume = GameAudio.SfxVolume;   // the saved SFX setting
        }
        else
        {
            Debug.LogWarning(
                "SoundManager: AudioSource is missing!"
            );
        }
    }


    // =========================================================
    // PLAYER SOUNDS
    // =========================================================

    public void PlayAttack1()
    {
        PlaySound(attack1);
    }


    public void PlayAttack2()
    {
        PlaySound(attack2);
    }


    public void PlayAttack3()
    {
        PlaySound(attack3);
    }


    public void PlayJump()
    {
        PlaySound(jump);
    }


    public void PlayDoubleJump()
    {
        PlaySound(doubleJump);
    }


    public void PlayDash()
    {
        PlaySound(dash);
    }


    public void PlayHurt()
    {
        PlaySound(hurt);
    }


    public void PlayFootstep()
    {
        PlaySound(footstep);
    }


    public void PlayHeal()
    {
        PlaySound(heal);
    }


    // =========================================================
    // DEATH SOUND
    // =========================================================

    public void PlayDeath()
    {
        if (audioSource == null)
        {
            Debug.LogWarning(
                "SoundManager: AudioSource is missing!"
            );

            return;
        }


        if (death == null)
        {
            Debug.LogWarning(
                "SoundManager: Death AudioClip is missing!"
            );

            return;
        }


        Debug.Log(
            "DEATH SOUND TRIGGERED!"
        );


        audioSource.PlayOneShot(death);
    }


    // =========================================================
    // UI SOUNDS
    // =========================================================

    public void PlayButtonClick()
    {
        PlaySound(buttonClick);
    }


    public void PlayButtonHover()
    {
        PlaySound(buttonHover);
    }


    public void PlayRestart()
    {
        PlaySound(restart);
    }


    public void PlayQuit()
    {
        PlaySound(quit);
    }


    // =========================================================
    // PLAY SOUND
    // =========================================================

    private void PlaySound(AudioClip clip)
    {
        if (audioSource == null)
        {
            Debug.LogWarning(
                "SoundManager: AudioSource is missing!"
            );

            return;
        }


        if (clip == null)
        {
            Debug.LogWarning(
                "SoundManager: AudioClip is missing!"
            );

            return;
        }


        audioSource.PlayOneShot(clip);
    }
}