using UnityEngine;
using UnityEngine.SceneManagement;

// Which levels are open. Progress lives in memory only: it is NOT saved, so every time the
// game starts (or Play mode is entered in Unity) only Level 1 is open again.
public static class LevelProgress
{
    public const int LevelCount = 12;

    private static int unlocked = 1;

    // runs every time the game / Play mode starts, even with domain reload disabled
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnStart()
    {
        unlocked = 1;
    }

    public static int Unlocked { get { return Mathf.Clamp(unlocked, 1, LevelCount); } }

    public static bool IsUnlocked(int level) { return level <= Unlocked; }

    public static void Unlock(int level)
    {
        level = Mathf.Clamp(level, 1, LevelCount);
        if (level > unlocked) unlocked = level;
    }

    public static int NumberOf(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName) || !sceneName.StartsWith("Level ")) return 0;
        int n;
        return int.TryParse(sceneName.Substring(6).Trim(), out n) ? n : 0;
    }

    public static void CompleteCurrentLevel()
    {
        int c = NumberOf(SceneManager.GetActiveScene().name);
        if (c > 0) Unlock(c + 1);
    }

    public static void Reset() { unlocked = 1; }
}
