using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// =============================================================
// MUSHROOM MONSTER BUILDER
//
//   Tools > Mushroom Monsters > Build Prefabs
//
// Makes, in Assets/Bladebound/Enemies/Mushroom:
//   - the animation clips and the animator of Sporeling, Mawcap
//     and Toadstool Brute (from the sprites cut by MushroomMonsterSlicer)
//   - the three prefabs, ready to drop into a level
// Safe to run again: it rebuilds them.
// =============================================================

public static class MushroomMonsterBuilder
{
    private const string Folder = "Assets/Bladebound/Enemies/Mushroom";

    private static Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();

    [MenuItem("Tools/Mushroom Monsters/Build Prefabs")]
    public static void BuildMenu()
    {
        Debug.Log(BuildAll());
    }

    public static string BuildAll()
    {
        System.Text.StringBuilder log = new System.Text.StringBuilder();

        sprites.Clear();

        foreach (string sheet in new[] { "Mawcap_uniform", "Sporeling_uniform", "ToadstoolBrute_uniform" })
        {
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(Folder + "/" + sheet + ".png"))
            {
                Sprite s = o as Sprite;

                if (s != null)
                    sprites[s.name] = s;
            }
        }

        if (sprites.Count < 100)
            return "The mushroom sheets are not sliced yet (found " + sprites.Count + " sprites). Run Tools > Mushroom Monsters > Build Sprites first.";

        log.AppendLine(BuildSporeling());
        log.AppendLine(BuildMawcap());
        log.AppendLine(BuildBrute());

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        return log.ToString();
    }

    // ---------------------------------------------------------
    // SPORELING
    // ---------------------------------------------------------
    private static string BuildSporeling()
    {
        AnimationClip idle = Clip("Sporeling", "Idle", "Spo_idle_", 8, 9f, true);
        AnimationClip walk = Clip("Sporeling", "Walk", "Spo_walk_", 8, 12f, true);
        AnimationClip attack = Clip("Sporeling", "SporeBurst", "Spo_attack_", 9, 11f, false);
        AnimationClip hit = Clip("Sporeling", "Hit", "Spo_hit_", 5, 12f, false);
        AnimationClip death = Clip("Sporeling", "Death", "Spo_death_", 10, 10f, false);

        AnimatorController c = NewController("Sporeling");
        c.AddParameter("Walk", AnimatorControllerParameterType.Bool);
        c.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        c.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
        c.AddParameter("Die", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine sm = c.layers[0].stateMachine;
        AnimatorState sIdle = State(sm, "Idle", idle, 0, 0);
        AnimatorState sWalk = State(sm, "Walk", walk, 0, 90);
        AnimatorState sAttack = State(sm, "Spore Burst", attack, 260, 0);
        AnimatorState sHit = State(sm, "Hit", hit, 260, 90);
        AnimatorState sDeath = State(sm, "Death", death, 260, 180);
        sm.defaultState = sIdle;

        BoolBoth(sIdle, sWalk, "Walk");
        FromAny(sm, sAttack, "Attack", sIdle);
        FromAny(sm, sHit, "Hit", sIdle);
        Death(sm, sDeath);
        EditorUtility.SetDirty(c);

        GameObject prefab = MakePrefab("Sporeling", c, "Spo_idle_0", 1.15f, new Vector2(0.85f, 1.0f), new Vector2(0f, 0.52f), MushroomKind.Sporeling,
            35f, 9f, 2.1f, 2.5f, 1.5f, 11f, 4.2f);

        return "Sporeling prefab: " + AssetDatabase.GetAssetPath(prefab);
    }

    // ---------------------------------------------------------
    // MAWCAP
    // ---------------------------------------------------------
    private static string BuildMawcap()
    {
        AnimationClip idle = Clip("Mawcap", "Idle", "Maw_idle_", 7, 8f, true);
        AnimationClip alert = Clip("Mawcap", "Alert", "Maw_alert_", 5, 9f, true);
        AnimationClip attack = Clip("Mawcap", "SnapBite", "Maw_attack_", 9, 14f, false);
        AnimationClip recovery = Clip("Mawcap", "Recovery", "Maw_recovery_", 6, 10f, false);
        AnimationClip hit = Clip("Mawcap", "Hit", "Maw_hit_", 6, 12f, false);
        AnimationClip death = Clip("Mawcap", "Death", "Maw_death_", 7, 9f, false);

        AnimatorController c = NewController("Mawcap");
        c.AddParameter("Walk", AnimatorControllerParameterType.Bool);
        c.AddParameter("Alert", AnimatorControllerParameterType.Bool);
        c.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        c.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
        c.AddParameter("Die", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine sm = c.layers[0].stateMachine;
        AnimatorState sIdle = State(sm, "Idle", idle, 0, 0);
        AnimatorState sAlert = State(sm, "Alert", alert, 0, 90);
        AnimatorState sAttack = State(sm, "Snap Bite", attack, 260, 0);
        AnimatorState sRecovery = State(sm, "Recovery", recovery, 520, 0);
        AnimatorState sHit = State(sm, "Hit", hit, 260, 90);
        AnimatorState sDeath = State(sm, "Death", death, 260, 180);
        sm.defaultState = sIdle;

        BoolBoth(sIdle, sAlert, "Alert");
        FromAny(sm, sAttack, "Attack", sRecovery);
        AnimatorStateTransition done = sRecovery.AddTransition(sIdle);
        done.hasExitTime = true; done.exitTime = 1f; done.duration = 0f;
        FromAny(sm, sHit, "Hit", sIdle);
        Death(sm, sDeath);
        EditorUtility.SetDirty(c);

        GameObject prefab = MakePrefab("Mawcap", c, "Maw_idle_0", 1.7f, new Vector2(1.05f, 0.95f), new Vector2(0f, 0.5f), MushroomKind.Mawcap,
            60f, 18f, 3.0f, 3.2f, 1.0f, 9f, 0f);

        return "Mawcap prefab: " + AssetDatabase.GetAssetPath(prefab);
    }

    // ---------------------------------------------------------
    // TOADSTOOL BRUTE
    // ---------------------------------------------------------
    private static string BuildBrute()
    {
        AnimationClip idle = Clip("ToadstoolBrute", "Idle", "Brute_idle_", 6, 7f, true);
        AnimationClip walk = Clip("ToadstoolBrute", "Walk", "Brute_walk_", 7, 9f, true);
        AnimationClip windup = Clip("ToadstoolBrute", "AttackWindup", "Brute_windup_", 4, 8f, false);
        AnimationClip slam = Clip("ToadstoolBrute", "MushroomSlam", "Brute_slam_", 4, 8f, false);
        AnimationClip recovery = Clip("ToadstoolBrute", "Recovery", "Brute_recovery_", 4, 8f, false);
        AnimationClip hit = Clip("ToadstoolBrute", "Hit", "Brute_hit_", 3, 10f, false);
        AnimationClip death = Clip("ToadstoolBrute", "Death", "Brute_death_", 7, 8f, false);

        AnimatorController c = NewController("ToadstoolBrute");
        c.AddParameter("Walk", AnimatorControllerParameterType.Bool);
        c.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        c.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
        c.AddParameter("Die", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine sm = c.layers[0].stateMachine;
        AnimatorState sIdle = State(sm, "Idle", idle, 0, 0);
        AnimatorState sWalk = State(sm, "Walk", walk, 0, 90);
        AnimatorState sWindup = State(sm, "Attack Wind-up", windup, 260, 0);
        AnimatorState sSlam = State(sm, "Mushroom Slam", slam, 520, 0);
        AnimatorState sRecovery = State(sm, "Recovery", recovery, 780, 0);
        AnimatorState sHit = State(sm, "Hit", hit, 260, 90);
        AnimatorState sDeath = State(sm, "Death", death, 260, 180);
        sm.defaultState = sIdle;

        BoolBoth(sIdle, sWalk, "Walk");
        FromAny(sm, sWindup, "Attack", sSlam);

        AnimatorStateTransition t1 = sSlam.AddTransition(sRecovery);
        t1.hasExitTime = true; t1.exitTime = 1f; t1.duration = 0f;
        AnimatorStateTransition t2 = sRecovery.AddTransition(sIdle);
        t2.hasExitTime = true; t2.exitTime = 1f; t2.duration = 0f;

        FromAny(sm, sHit, "Hit", sIdle);
        Death(sm, sDeath);
        EditorUtility.SetDirty(c);

        GameObject prefab = MakePrefab("Toadstool Brute", c, "Brute_idle_0", 2.3f, new Vector2(1.05f, 1.1f), new Vector2(0f, 0.58f), MushroomKind.ToadstoolBrute,
            130f, 22f, 3.1f, 4.0f, 1.8f, 12f, 2.6f);

        return "Toadstool Brute prefab: " + AssetDatabase.GetAssetPath(prefab);
    }

    // ---------------------------------------------------------
    // helpers
    // ---------------------------------------------------------
    private static AnimationClip Clip(string monster, string clipName, string prefix, int count, float fps, bool loop)
    {
        string path = Folder + "/" + monster + "_" + clipName + ".anim";
        AssetDatabase.DeleteAsset(path);

        AnimationClip clip = new AnimationClip();
        clip.frameRate = fps;

        ObjectReferenceKeyframe[] keys = new ObjectReferenceKeyframe[count];

        for (int i = 0; i < count; i++)
        {
            keys[i] = new ObjectReferenceKeyframe();
            keys[i].time = i / fps;
            keys[i].value = sprites[prefix + i];
        }

        EditorCurveBinding binding = new EditorCurveBinding();
        binding.type = typeof(SpriteRenderer);
        binding.path = "";
        binding.propertyName = "m_Sprite";
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }

    private static AnimatorController NewController(string monster)
    {
        string path = Folder + "/" + monster + ".controller";
        AssetDatabase.DeleteAsset(path);
        return AnimatorController.CreateAnimatorControllerAtPath(path);
    }

    private static AnimatorState State(AnimatorStateMachine sm, string name, Motion motion, float x, float y)
    {
        AnimatorState s = sm.AddState(name, new Vector3(250 + x, y, 0));
        s.motion = motion;
        return s;
    }

    private static void BoolBoth(AnimatorState a, AnimatorState b, string param)
    {
        AnimatorStateTransition ab = a.AddTransition(b);
        ab.hasExitTime = false; ab.duration = 0.05f;
        ab.AddCondition(AnimatorConditionMode.If, 0f, param);

        AnimatorStateTransition ba = b.AddTransition(a);
        ba.hasExitTime = false; ba.duration = 0.05f;
        ba.AddCondition(AnimatorConditionMode.IfNot, 0f, param);
    }

    private static void FromAny(AnimatorStateMachine sm, AnimatorState to, string trigger, AnimatorState after)
    {
        AnimatorStateTransition into = sm.AddAnyStateTransition(to);
        into.hasExitTime = false; into.duration = 0f; into.canTransitionToSelf = false;
        into.AddCondition(AnimatorConditionMode.If, 0f, trigger);

        AnimatorStateTransition outOf = to.AddTransition(after);
        outOf.hasExitTime = true; outOf.exitTime = 1f; outOf.duration = 0f;
    }

    private static void Death(AnimatorStateMachine sm, AnimatorState death)
    {
        AnimatorStateTransition t = sm.AddAnyStateTransition(death);
        t.hasExitTime = false; t.duration = 0f; t.canTransitionToSelf = false;
        t.AddCondition(AnimatorConditionMode.If, 0f, "Die");
    }

    private static GameObject MakePrefab(string name, AnimatorController controller, string firstSprite, float scale,
        Vector2 boxSize, Vector2 boxOffset, MushroomKind kind,
        float health, float damage, float attackRange, float attackRadius, float cooldown, float detection, float walkSpeed)
    {
        GameObject go = new GameObject(name);
        go.transform.localScale = new Vector3(scale, scale, 1f);
        go.tag = "Enemy";
        go.layer = LayerMask.NameToLayer("Enemy");

        // the pictures have their pivot at the feet, so the monster stands exactly on the ground
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprites[firstSprite];
        sr.sortingOrder = 2;

        Animator animator = go.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;

        Rigidbody2D body = go.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Dynamic;
        body.gravityScale = 3f;
        body.constraints = RigidbodyConstraints2D.FreezeRotation;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.size = boxSize;
        box.offset = boxOffset;

        MushroomEnemyAI ai = go.AddComponent<MushroomEnemyAI>();
        ai.kind = kind;
        ai.animator = animator;
        ai.spriteRenderer = sr;
        ai.maxHealth = health;
        ai.damage = damage;
        ai.attackRange = attackRange;
        ai.attackRadius = attackRadius;
        ai.attackCooldown = cooldown;
        ai.detectionRange = detection;
        ai.walkSpeed = walkSpeed;

        go.AddComponent<EnemyHealthBar>();

        string path = Folder + "/" + name.Replace(" ", "") + ".prefab";
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);

        return prefab;
    }
}
