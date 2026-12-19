using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// =============================================================
// GAME BALANCE  -  every health and damage number in ONE place
//
// To change a number: edit it in Table() below, then run
//     Tools > Game Balance > Apply To All Levels
// It writes the values into every level (1-9) and every enemy
// prefab, so all enemies of the same kind always match.
//
// Safe to run again and again. A level that already has unsaved
// changes is updated in memory but NOT saved (so it never saves
// somebody else's half-finished work).
// =============================================================

public static class GameBalanceTool
{
    // ---------------------------------------------------------
    // THE NUMBERS      type name -> field name -> value
    //
    //  PLAYER   100 HP.   Attack 1 = 10, Attack 2 = 15, Attack 3 = 25
    //
    //  ENEMY        HP    DAMAGE
    //  Slime        30    8
    //  Spider       40    8 (web) / 12 (pounce)
    //  Ghost        50    10
    //  Skeleton     60    12
    //  Goblin       80    15
    //  Sand Wraith  70    12 bolt / 15 sandstorm / 14 dash
    //  Scarab Brute 90    14 bite / 18 charge / 16 ground slam
    //  Toxic Toad   55    10 spit / 14 leap / 12 splash / 4 per puddle tick
    //  Vine Strangler 120 14 whip / 12 root snare / 10 vine grab
    //  Frost Wolf   120   12 bite / 18 pounce / 10 howl
    //  Frost Witch  100   12 bolt / 15 trap / 18 lance / 20 nova
    //  Frost Fang   500   15-28 depending on the attack (boss)
    // ---------------------------------------------------------
    private static Dictionary<string, Dictionary<string, float>> Table()
    {
        var t = new Dictionary<string, Dictionary<string, float>>();

        // ----- player -----
        t["PlayerHealth"] = new Dictionary<string, float>
        {
            { "maxHealth", 100 },
            { "invincibilityDuration", 0.4f }
        };

        t["SlashDamage"] = new Dictionary<string, float>
        {
            { "attack1Damage", 10 },
            { "attack2Damage", 15 },
            { "attack3Damage", 25 }
        };

        // ----- player animation timing (matches the animation clips) -----
        t["PlayerController"] = new Dictionary<string, float>
        {
            { "attack1Duration", 0.28f },
            { "attack2Duration", 0.27f },
            { "attack3Duration", 0.35f },
            { "attack1HitPoint", 0.4f },
            { "attack2HitPoint", 0.4f },
            { "attack3HitPoint", 0.5f },
            { "attackMoveMultiplier", 0.25f },
            { "groundCheckDistance", 0.15f }
        };

        // ----- Slime -----
        t["SlimeHealth"]  = new Dictionary<string, float> { { "maxHealth", 30 } };
        t["SlimeEnemyAI"] = new Dictionary<string, float> { { "attackDamage", 8 } };

        // ----- Spider -----
        t["SpiderHealth"] = new Dictionary<string, float> { { "maxHealth", 40 } };
        t["SpiderAI"]     = new Dictionary<string, float> { { "webDamage", 8 }, { "pounceDamage", 12 }, { "pounceDuration", 0.74f } };

        // ----- Ghost -----
        t["GhostHealth"] = new Dictionary<string, float> { { "maxHealth", 50 } };
        t["GhostAI"]     = new Dictionary<string, float> { { "maxHealth", 50 }, { "attackDamage", 10 }, { "attackDuration", 0.63f } };

        // ----- Skeleton -----
        t["SkeletonHealth"] = new Dictionary<string, float> { { "maxHealth", 60 } };
        t["SkeletonAI"]     = new Dictionary<string, float> { { "maxHealth", 60 }, { "attackDamage", 12 } };

        // ----- Goblin -----
        t["GoblinHealth"] = new Dictionary<string, float> { { "maxHealth", 80 } };
        t["GoblinEnemy"]  = new Dictionary<string, float> { { "attackDamage", 15 }, { "attackHitDelay", 0.45f }, { "attackDuration", 1.0f } };

        // ----- Vine Strangler -----
        t["VineStranglerAI"] = new Dictionary<string, float>
        {
            { "maxHealth", 120 },
            { "whipDamage", 14 },
            { "snareDamage", 12 },
            { "grabDamage", 10 }
        };

        // ----- Toxic Toad -----
        t["ToxicToadAI"] = new Dictionary<string, float>
        {
            { "maxHealth", 55 },
            { "spitDamage", 10 },
            { "leapDamage", 14 },
            { "splashDamage", 12 },
            { "puddleDamage", 4 }
        };

        // ----- Scarab Brute -----
        t["ScarabBruteAI"] = new Dictionary<string, float>
        {
            { "maxHealth", 90 },
            { "mandibleDamage", 14 },
            { "chargeDamage", 18 },
            { "slamDamage", 16 }
        };

        // ----- Sand Wraith -----
        t["SandWraithAI"] = new Dictionary<string, float>
        {
            { "maxHealth", 70 },
            { "boltDamage", 12 },
            { "burstDamage", 15 },
            { "dashDamage", 14 }
        };

        // ----- Frost Wolf -----
        t["FrostWolfAI"] = new Dictionary<string, float>
        {
            { "maxHealth", 120 },
            { "biteDamage", 12 },
            { "pounceDamage", 18 },
            { "howlDamage", 10 }
        };

        // ----- Frost Witch -----
        t["FrostWitchAI"] = new Dictionary<string, float>
        {
            { "maxHealth", 100 },
            { "iceBoltDamage", 12 },
            { "frostTrapDamage", 15 },
            { "iceLanceDamage", 18 },
            { "frostNovaDamage", 20 }
        };

        // ----- Frost Fang (boss) -----
        t["FrostFangAI"] = new Dictionary<string, float>
        {
            { "maxHealth", 500 },
            { "smashDamage", 20 },
            { "shockwaveDamage", 15 },
            { "boulderDamage", 25 },
            { "fallingIceDamage", 15 },
            { "iceShardsDamage", 18 },
            { "chargeDamage", 28 }
        };

        return t;
    }

    // ---------------------------------------------------------
    // MENU
    // ---------------------------------------------------------
    [MenuItem("Tools/Game Balance/Apply To All Levels")]
    public static void ApplyFromMenu()
    {
        Debug.Log(Run());
    }

    // ---------------------------------------------------------
    // APPLY
    // ---------------------------------------------------------
    public static string Run()
    {
        var table = Table();
        var log = new StringBuilder();

        // ===== 1) enemy / player prefabs =====
        string[] folders = { "Assets/Assets2", "Assets/Script", "Assets/Bladebound", "Assets/Prefabs" };
        var existing = new List<string>();

        foreach (string f in folders)
        {
            if (AssetDatabase.IsValidFolder(f))
                existing.Add(f);
        }

        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", existing.ToArray()))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);

            GameObject root = PrefabUtility.LoadPrefabContents(path);

            int changed = ApplyTo(root, table);

            if (changed > 0)
            {
                PrefabUtility.SaveAsPrefabAsset(root, path);
                log.AppendLine("prefab updated: " + path + "  (" + changed + " values)");
            }

            PrefabUtility.UnloadPrefabContents(root);
        }

        // ===== 2) levels =====
        for (int level = 1; level <= 12; level++)
        {
            string path = "Assets/Scenes/Level " + level + ".unity";

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null)
                continue;

            Scene scene = SceneManager.GetSceneByPath(path);
            bool openedHere = false;
            bool wasDirty = false;

            if (!scene.isLoaded)
            {
                scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                openedHere = true;
            }
            else
            {
                wasDirty = scene.isDirty;
            }

            int changed = 0;

            foreach (GameObject root in scene.GetRootGameObjects())
                changed += ApplyTo(root, table);

            if (changed > 0)
            {
                if (wasDirty)
                {
                    log.AppendLine("Level " + level + ": " + changed + " values changed IN MEMORY only " +
                                   "(scene already had unsaved changes - please save it yourself)");
                }
                else
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                    log.AppendLine("Level " + level + ": " + changed + " values changed and saved");
                }
            }
            else
            {
                log.AppendLine("Level " + level + ": already up to date");
            }

            if (openedHere)
                EditorSceneManager.CloseScene(scene, true);
        }

        AssetDatabase.SaveAssets();

        return "GAME BALANCE APPLIED\n" + log;
    }

    // Writes the table values into every matching component under root.
    // Returns how many values actually changed.
    private static int ApplyTo(GameObject root, Dictionary<string, Dictionary<string, float>> table)
    {
        int changed = 0;

        foreach (MonoBehaviour mb in root.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (mb == null)
                continue;

            Dictionary<string, float> fields;

            if (!table.TryGetValue(mb.GetType().Name, out fields))
                continue;

            SerializedObject so = new SerializedObject(mb);
            bool any = false;

            foreach (KeyValuePair<string, float> kv in fields)
            {
                SerializedProperty prop = so.FindProperty(kv.Key);

                if (prop == null)
                    continue;

                if (prop.propertyType == SerializedPropertyType.Integer)
                {
                    int v = Mathf.RoundToInt(kv.Value);

                    if (prop.intValue != v)
                    {
                        prop.intValue = v;
                        any = true;
                        changed++;
                    }
                }
                else if (prop.propertyType == SerializedPropertyType.Float)
                {
                    if (!Mathf.Approximately(prop.floatValue, kv.Value))
                    {
                        prop.floatValue = kv.Value;
                        any = true;
                        changed++;
                    }
                }
            }

            if (any)
            {
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(mb);
            }
        }

        return changed;
    }
}
