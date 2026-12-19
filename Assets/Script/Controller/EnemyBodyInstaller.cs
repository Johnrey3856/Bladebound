using UnityEngine;

// =============================================================
// ENEMY BODY INSTALLER
//
// Starts by itself when the game starts (nothing to place in any scene).
// Once a second it looks for enemies that do not have a body boundary yet
// and gives them one (see EnemyBodyBoundary). This covers every enemy in
// every level, and enemies that appear while you play.
// =============================================================

public class EnemyBodyInstaller : MonoBehaviour
{
    private static bool created;
    private float nextScan;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (created)
            return;

        created = true;

        GameObject go = new GameObject("Enemy Body Installer");
        DontDestroyOnLoad(go);
        go.AddComponent<EnemyBodyInstaller>();
    }

    private void Update()
    {
        if (Time.unscaledTime < nextScan)
            return;

        nextScan = Time.unscaledTime + 1f;

        Scan();
    }

    private void Scan()
    {
        Install<SlimeHealth>();
        Install<SkeletonHealth>();
        Install<SkeletonAI>();
        Install<GhostHealth>();
        Install<GhostAI>();
        Install<GoblinHealth>();
        Install<GoblinEnemy>();
        Install<SpiderHealth>();
        Install<SpiderAI>();
        Install<FrostWolfAI>();
        Install<FrostWitchAI>();
        Install<FrostFangAI>();
        Install<IgnivarAI>();
        Install<SkyEnemyAI>();
        Install<GraveEnemyAI>();
        Install<SandWraithAI>();
        Install<ScarabBruteAI>();
        Install<ToxicToadAI>();
        Install<VineStranglerAI>();
        Install<MushroomEnemyAI>();
        Install<CyberEnemyAI>();
        Install<CyberOverlordAI>();
    }

    private static void Install<T>() where T : Component
    {
        foreach (T enemy in FindObjectsByType<T>(FindObjectsSortMode.None))
        {
            if (enemy != null)
                EnemyBodyBoundary.Attach(enemy.gameObject);
        }
    }
}
