using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// =============================================================
// OPTIONS MENU  -  Music and SFX volume
//
// Used by both the pause menu and the starting menu.
//   Open()  shows the options screen
//   Close() hides it (the Back button and the Esc key do this)
//
// - Moving a slider changes the volume right away.
// - Letting go of the SFX slider plays a sample sound effect so you
//   can hear the level you picked.
// - While the game is paused the music is paused too, so the options
//   screen switches it back on to let you hear the music slider.
// - Everything is saved automatically.
// =============================================================

public class OptionsMenu : MonoBehaviour
{
    [Header("Music")]
    [SerializeField] private Slider musicSlider;
    [SerializeField] private TMP_Text musicValue;

    [Header("Sound effects")]
    [SerializeField] private Slider sfxSlider;
    [SerializeField] private TMP_Text sfxValue;

    [Header("Other")]
    [SerializeField] private Button backButton;

    [Tooltip("Played when you let go of the SFX slider, so you can hear the volume.")]
    [SerializeField] private AudioClip sfxPreviewClip;

    private AudioSource previewSource;
    private bool musicWokenForPreview;
    private bool wired;

    public bool IsOpen { get { return gameObject.activeSelf; } }

    private void Awake()
    {
        Wire();
    }

    // Hooks the controls up once (safe to call more than once)
    private void Wire()
    {
        if (wired)
            return;

        wired = true;

        if (musicSlider != null)
        {
            musicSlider.minValue = 0f;
            musicSlider.maxValue = 1f;
            musicSlider.wholeNumbers = false;
            musicSlider.onValueChanged.AddListener(OnMusicSlider);
            AddReleaseSave(musicSlider.gameObject, false);
        }

        if (sfxSlider != null)
        {
            sfxSlider.minValue = 0f;
            sfxSlider.maxValue = 1f;
            sfxSlider.wholeNumbers = false;
            sfxSlider.onValueChanged.AddListener(OnSfxSlider);
            AddReleaseSave(sfxSlider.gameObject, true);
        }

        if (backButton != null)
            backButton.onClick.AddListener(Close);
    }

    // Runs when the slider is let go: save, and (for SFX) play the sample
    private void AddReleaseSave(GameObject sliderObject, bool playSample)
    {
        EventTrigger trigger = sliderObject.GetComponent<EventTrigger>();

        if (trigger == null)
            trigger = sliderObject.AddComponent<EventTrigger>();

        EventTrigger.Entry entry = new EventTrigger.Entry();
        entry.eventID = EventTriggerType.PointerUp;

        entry.callback.AddListener(delegate
        {
            GameAudio.Save();

            if (playSample)
                PlaySfxSample();
        });

        trigger.triggers.Add(entry);
    }

    private void OnEnable()
    {
        Wire();

        Refresh();

        // The music is paused while the game is paused - switch it on so the
        // music slider can actually be heard.
        if (Time.timeScale == 0f && BackgroundMusic.Instance != null)
        {
            BackgroundMusic.Instance.ResumeMusic();
            musicWokenForPreview = true;
        }
    }

    private void OnDisable()
    {
        GameAudio.Save();

        // Back to the paused game: music off again
        if (musicWokenForPreview && Time.timeScale == 0f && BackgroundMusic.Instance != null)
            BackgroundMusic.Instance.PauseMusic();

        musicWokenForPreview = false;
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            Close();
    }

    // =========================================================
    // OPEN / CLOSE
    // =========================================================

    public void Open()
    {
        gameObject.SetActive(true);
    }

    public void Close()
    {
        gameObject.SetActive(false);
    }

    // =========================================================
    // SLIDERS
    // =========================================================

    // Shows the saved volumes (without triggering the slider events)
    private void Refresh()
    {
        float music = GameAudio.MusicVolume;
        float sfx = GameAudio.SfxVolume;

        if (musicSlider != null)
            musicSlider.SetValueWithoutNotify(music);

        if (sfxSlider != null)
            sfxSlider.SetValueWithoutNotify(sfx);

        ShowPercent(musicValue, music);
        ShowPercent(sfxValue, sfx);
    }

    private void OnMusicSlider(float value)
    {
        GameAudio.MusicVolume = value;
        ShowPercent(musicValue, value);
    }

    private void OnSfxSlider(float value)
    {
        GameAudio.SfxVolume = value;
        ShowPercent(sfxValue, value);
    }

    private static void ShowPercent(TMP_Text label, float value)
    {
        if (label != null)
            label.text = Mathf.RoundToInt(value * 100f) + "%";
    }

    // =========================================================
    // SAMPLE SOUND
    // =========================================================

    private void PlaySfxSample()
    {
        if (sfxPreviewClip == null)
            return;

        if (previewSource == null)
        {
            previewSource = gameObject.AddComponent<AudioSource>();
            previewSource.playOnAwake = false;
            previewSource.loop = false;
        }

        // the volume of the sample is the SFX volume itself
        previewSource.PlayOneShot(sfxPreviewClip, GameAudio.SfxVolume);
    }
}
