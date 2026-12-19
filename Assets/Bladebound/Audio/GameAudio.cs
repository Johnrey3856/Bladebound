using System;
using UnityEngine;

// =============================================================
// GAME AUDIO  -  the Music and SFX volume settings
//
// One place that remembers the two volumes (0 = silent, 1 = full),
// saves them between play sessions, and tells every sound player to
// update the moment a slider moves.
//
//   Music  -> BackgroundMusic listens and sets its AudioSource volume
//   SFX    -> SoundManager listens and sets its AudioSource volume
//
// The numbers are exact: the slider value IS the AudioSource volume
// (50% on the slider = AudioSource.volume 0.5).
// =============================================================

public static class GameAudio
{
    // (not "MusicVolume": the old unused MusicManager class stored a value under that name)
    public const string MusicKey = "Bladebound.MusicVolume";
    public const string SfxKey = "Bladebound.SfxVolume";

    // The first time the game runs: music as it already was in every
    // scene (0.5), sound effects at full volume (as SoundManager had it).
    public const float DefaultMusic = 0.5f;
    public const float DefaultSfx = 1f;

    // Raised whenever either volume changes
    public static event Action Changed;

    private static bool loaded;
    private static float music = DefaultMusic;
    private static float sfx = DefaultSfx;

    // Make sure nothing stale survives if Unity keeps statics between plays
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        loaded = false;
        Changed = null;
    }

    private static void Load()
    {
        if (loaded)
            return;

        music = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicKey, DefaultMusic));
        sfx = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxKey, DefaultSfx));

        loaded = true;
    }

    public static float MusicVolume
    {
        get
        {
            Load();
            return music;
        }
        set
        {
            Load();

            value = Mathf.Clamp01(value);

            if (Mathf.Approximately(music, value))
                return;

            music = value;

            PlayerPrefs.SetFloat(MusicKey, music);

            if (Changed != null)
                Changed();
        }
    }

    public static float SfxVolume
    {
        get
        {
            Load();
            return sfx;
        }
        set
        {
            Load();

            value = Mathf.Clamp01(value);

            if (Mathf.Approximately(sfx, value))
                return;

            sfx = value;

            PlayerPrefs.SetFloat(SfxKey, sfx);

            if (Changed != null)
                Changed();
        }
    }

    // Writes the settings to disk (called when a slider is released and
    // when the options screen closes)
    public static void Save()
    {
        PlayerPrefs.Save();
    }
}
