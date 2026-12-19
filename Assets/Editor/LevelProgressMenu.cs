using UnityEditor;
using UnityEngine;

public static class LevelProgressMenu
{
    [MenuItem("Tools/Level Progress/Reset (only Level 1 open)")]
    static void ResetAll() { LevelProgress.Reset(); Debug.Log("Level progress reset."); }

    [MenuItem("Tools/Level Progress/Unlock All Levels")]
    static void UnlockAll() { LevelProgress.Unlock(LevelProgress.LevelCount); Debug.Log("All levels unlocked."); }
}
