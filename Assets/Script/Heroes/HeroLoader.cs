using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Applies the hero chosen on the hero-select screen when a level loads.</summary>
public static class HeroLoader
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded += (s, m) => Apply();
        Apply();
    }

    public static void Apply()
    {
        string id = HeroSelection.Current;
        if (id == HeroSelection.Warrior) return;                       // the scene player already is the Warrior

        PlayerController pc = Object.FindObjectOfType<PlayerController>();
        if (pc == null) return;

        HeroProfile profile = Resources.Load<HeroProfile>("Heroes/" + id);
        if (profile != null) profile.ApplyTo(pc);
    }
}
