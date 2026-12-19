using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Sound effects for the heroes:
//  - Guard (Q, warrior and spearman): shield sound when the guard goes up
//  - Tornado Strike (E, warrior): sword combo sound
//  - Berserker mode (R, warrior): its own music, loops while it lasts (the level music is turned down)
//  - Spearman skills: HeroSkillRunner calls HeroSfx.Skill(index)
public class HeroSfxWatcher : MonoBehaviour
{
    private PlayerGuard guard;
    private PlayerSpecialAttack special;
    private bool wasGuard, wasCast, wasBerserk;
    private AudioSource music;
    private float findAt;
    private float bgBefore = -1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (FindFirstObjectByType<HeroSfxWatcher>() != null) return;
        GameObject go = new GameObject("Hero SFX Watcher");
        DontDestroyOnLoad(go);
        go.AddComponent<HeroSfxWatcher>();
    }

    private void Awake()
    {
        SceneManager.sceneLoaded += OnLoaded;
        GameAudio.Changed += OnAudioChanged;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnLoaded;
        GameAudio.Changed -= OnAudioChanged;
    }

    private void OnLoaded(Scene s, LoadSceneMode m)
    {
        guard = null; special = null;
        wasGuard = wasCast = false;
        StopBerserkMusic();
        findAt = 0f;
    }

    private void OnAudioChanged()
    {
        if (music != null && music.isPlaying) music.volume = GameAudio.MusicVolume;
    }

    private void Update()
    {
        if (guard == null && special == null)
        {
            if (Time.unscaledTime < findAt) return;
            findAt = Time.unscaledTime + 0.5f;
            PlayerController pc = FindFirstObjectByType<PlayerController>();
            if (pc == null) return;
            guard = pc.GetComponent<PlayerGuard>();
            special = pc.GetComponent<PlayerSpecialAttack>();
        }

        if (Time.timeScale <= 0f) return;

        if (guard != null)
        {
            bool g = guard.IsGuarding;
            if (g && !wasGuard) HeroSfx.Play(HeroSfx.Lib != null ? HeroSfx.Lib.guard : null, 1f, 1f);
            wasGuard = g;
        }

        if (special != null && special.isActiveAndEnabled)
        {
            bool c = special.IsCasting;
            if (c && !wasCast)
            {
                HeroSfx.Play(HeroSfx.Lib != null ? HeroSfx.Lib.combo39 : null, 1f, 0.9f);
                StartCoroutine(Again(0.45f, 1.0f));
            }
            wasCast = c;
        }

        bool b = BerserkerMode.Active;
        if (b && !wasBerserk) StartBerserkMusic();
        else if (!b && wasBerserk) StopBerserkMusic();
        wasBerserk = b;
    }

    private IEnumerator Again(float delay, float pitch)
    {
        yield return new WaitForSeconds(delay);
        if (special != null && special.IsCasting)
            HeroSfx.Play(HeroSfx.Lib != null ? HeroSfx.Lib.combo22 : null, 0.9f, pitch);
    }

    private void StartBerserkMusic()
    {
        if (HeroSfx.Lib == null || HeroSfx.Lib.berserkMusic == null) return;
        if (music == null)
        {
            music = gameObject.AddComponent<AudioSource>();
            music.playOnAwake = false;
            music.loop = true;
            music.spatialBlend = 0f;
        }
        music.clip = HeroSfx.Lib.berserkMusic;
        music.volume = GameAudio.MusicVolume;
        music.Play();

        if (BackgroundMusic.Instance != null)
            BackgroundMusic.Instance.SetVolume(GameAudio.MusicVolume * 0.12f);
    }

    private void StopBerserkMusic()
    {
        if (music != null) music.Stop();
        if (BackgroundMusic.Instance != null)
            BackgroundMusic.Instance.SetVolume(GameAudio.MusicVolume);
    }
}

public static class HeroSfx
{
    private static HeroSfxLibrary lib;
    private static AudioSource src;

    public static HeroSfxLibrary Lib
    {
        get
        {
            if (lib == null) lib = Resources.Load<HeroSfxLibrary>("HeroSfxLibrary");
            return lib;
        }
    }

    public static void Play(AudioClip clip, float vol, float pitch)
    {
        if (clip == null) return;
        if (src == null)
        {
            GameObject go = new GameObject("Hero SFX");
            Object.DontDestroyOnLoad(go);
            src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
        }
        src.pitch = pitch;
        src.PlayOneShot(clip, Mathf.Clamp01(vol * GameAudio.SfxVolume));
    }

    // Spearman skills: 0 Crescent Slash, 1 Spear Dash, 2 Whirlwind, 3 Spear Slam, 4 Phantom Rush
    public static void Skill(int index)
    {
        HeroSfxLibrary l = Lib;
        if (l == null) return;

        switch (index)
        {
            case 0: Play(l.combo19, 1f, 1.0f); break;
            case 1: Play(l.combo6, 1f, 1.1f); break;
            case 2: Play(l.combo22, 1f, 0.95f); Delayed(l.combo22, 0.4f, 1.1f); break;
            case 3: Play(l.combo39, 1f, 0.7f); break;
            default: Play(l.combo6, 1f, 1.25f); Delayed(l.combo19, 0.25f, 1.2f); break;
        }
    }

    private static void Delayed(AudioClip c, float t, float pitch)
    {
        HeroSfxWatcher w = Object.FindFirstObjectByType<HeroSfxWatcher>();
        if (w != null) w.StartCoroutine(DelayRoutine(c, t, pitch));
    }

    private static IEnumerator DelayRoutine(AudioClip c, float t, float pitch)
    {
        yield return new WaitForSeconds(t);
        Play(c, 0.9f, pitch);
    }
}
