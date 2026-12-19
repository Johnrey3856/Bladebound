using UnityEngine;

// =============================================================
// ENEMY TRACKER
//
// Counts how many enemies are still alive in the current level.
// An enemy counts as alive while its health is above 0 (so an
// enemy that is still playing its death animation is already
// counted as dead).
//
// Used by FinishPoint to keep the exit locked until the level
// is cleared. Works for every enemy type in the game.
// =============================================================

public static class EnemyTracker
{
    public static int CountAlive()
    {
        int alive = 0;

        foreach (SlimeHealth e in Object.FindObjectsByType<SlimeHealth>(FindObjectsSortMode.None))
            if (e.CurrentHealth > 0 && !Fallen(e)) alive++;

        foreach (SkeletonHealth e in Object.FindObjectsByType<SkeletonHealth>(FindObjectsSortMode.None))
            if (e.CurrentHealth > 0 && !Fallen(e)) alive++;

        foreach (GhostHealth e in Object.FindObjectsByType<GhostHealth>(FindObjectsSortMode.None))
            if (e.CurrentHealth > 0 && !Fallen(e)) alive++;

        foreach (SpiderHealth e in Object.FindObjectsByType<SpiderHealth>(FindObjectsSortMode.None))
            if (e.CurrentHealth > 0 && !Fallen(e)) alive++;

        foreach (GoblinHealth e in Object.FindObjectsByType<GoblinHealth>(FindObjectsSortMode.None))
            if (e.CurrentHealth > 0 && !Fallen(e)) alive++;

        foreach (FrostWolfAI e in Object.FindObjectsByType<FrostWolfAI>(FindObjectsSortMode.None))
            if (e.GetCurrentHealth() > 0f && !Fallen(e)) alive++;

        foreach (FrostWitchAI e in Object.FindObjectsByType<FrostWitchAI>(FindObjectsSortMode.None))
            if (e.GetCurrentHealth() > 0f && !Fallen(e)) alive++;

        foreach (FrostFangAI e in Object.FindObjectsByType<FrostFangAI>(FindObjectsSortMode.None))
            if (e.GetCurrentHealth() > 0f && !Fallen(e)) alive++;

        foreach (IgnivarAI e in Object.FindObjectsByType<IgnivarAI>(FindObjectsSortMode.None))
            if (e.GetCurrentHealth() > 0f && !Fallen(e)) alive++;

        foreach (SkyEnemyAI e in Object.FindObjectsByType<SkyEnemyAI>(FindObjectsSortMode.None))
            if (e.GetCurrentHealth() > 0f && !Fallen(e)) alive++;

        foreach (GraveEnemyAI e in Object.FindObjectsByType<GraveEnemyAI>(FindObjectsSortMode.None))
            if (e.GetCurrentHealth() > 0f && !Fallen(e)) alive++;

        foreach (SandWraithAI e in Object.FindObjectsByType<SandWraithAI>(FindObjectsSortMode.None))
            if (e.GetCurrentHealth() > 0f && !Fallen(e)) alive++;

        foreach (ScarabBruteAI e in Object.FindObjectsByType<ScarabBruteAI>(FindObjectsSortMode.None))
            if (e.GetCurrentHealth() > 0f && !Fallen(e)) alive++;

        foreach (ToxicToadAI e in Object.FindObjectsByType<ToxicToadAI>(FindObjectsSortMode.None))
            if (e.GetCurrentHealth() > 0f && !Fallen(e)) alive++;

        foreach (VineStranglerAI e in Object.FindObjectsByType<VineStranglerAI>(FindObjectsSortMode.None))
            if (e.GetCurrentHealth() > 0f && !Fallen(e)) alive++;

        foreach (CyberEnemyAI e in Object.FindObjectsByType<CyberEnemyAI>(FindObjectsSortMode.None))
            if (e.GetCurrentHealth() > 0f && !Fallen(e)) alive++;

        foreach (CyberOverlordAI e in Object.FindObjectsByType<CyberOverlordAI>(FindObjectsSortMode.None))
            if (e.GetCurrentHealth() > 0f && !Fallen(e)) alive++;

        foreach (MushroomEnemyAI e in Object.FindObjectsByType<MushroomEnemyAI>(FindObjectsSortMode.None))
            if (e.GetCurrentHealth() > 0f && !Fallen(e)) alive++;

        return alive;
    }

    // An enemy that fell far below the level (into the void) can never be killed,
    // so it must not keep the exit locked.
    private static bool Fallen(Component c)
    {
        return c.transform.position.y < -25f;
    }

    public static bool AllDead()
    {
        return CountAlive() == 0;
    }
}
