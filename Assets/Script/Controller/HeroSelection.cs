using UnityEngine;

/// <summary>Stores the chosen hero (Warrior is currently the only playable one).</summary>
public static class HeroSelection
{
    public const string Key = "Bladebound.Hero";
    public const string Warrior = "Warrior";

    public static string Current
    {
        get { return PlayerPrefs.GetString(Key, Warrior); }
        set { PlayerPrefs.SetString(Key, value); PlayerPrefs.Save(); }
    }
}
