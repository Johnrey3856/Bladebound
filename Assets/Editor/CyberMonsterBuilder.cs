using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// =============================================================
// CYBER MONSTER BUILDER
//
//   Tools > Cyber Monsters > Build Prefabs
//
// Makes, in Assets/Bladebound/Enemies/Cyber:
//   - the animation clips and animators of the Cyber Ninja Neon and
//     the Cyber Combat Drone (from the sprites cut by CyberMonsterSlicer)
//   - the drone's plasma bolt
//   - the prefabs, ready to drop into a level
// Safe to run again: it rebuilds them.
// =============================================================

public static class CyberMonsterBuilder
{
    private const string Folder = "Assets/Bladebound/Enemies/Cyber";

    private static Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();

    [MenuItem("Tools/Cyber Monsters/Build Prefabs")]
    public static void BuildMenu()
    {
        Debug.Log(BuildAll());
    }

    public static string BuildAll()
    {
        System.Text.StringBuilder log = new System.Text.StringBuilder();

        sprites.Clear();

        foreach (string sheet in new[] { "CyberDrone_uniform", "CyberNinja_uniform" })
        {
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(Folder + "/" + sheet + ".png"))
            {
                Sprite s = o as Sprite;

                if (s != null)
                    sprites[s.name] = s;
            }
        }

        if (sprites.Count < 80)
            return "The cyber sheets are not sliced yet (found " + sprites.Count + " sprites). Run Tools > Cyber Monsters > Build Sprites first.";

        GameObject bolt = BuildBolt();

        log.AppendLine(BuildNinja());
        log.AppendLine(BuildDrone(bolt));

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        return log.ToString();
    }

    // ---------------------------------------------------------
    // DRONE PLASMA BOLT (cut out of the drone sheet)
    // ---------------------------------------------------------
    private static GameObject BuildBolt()
    {
        string png = Folder + "/DroneBolt.png";

        Texture2D src = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        src.LoadImage(File.ReadAllBytes(Folder + "/CyberCombatDrone_clean.png"));

        int W = src.width, H = src.height;
        int x0 = 488, y0 = 266, w = 116, h = 60;       // top-down box around the comet
        Color32[] all = src.GetPixels32();
        Color32[] outPix = new Color32[w * h];

        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                outPix[(h - 1 - y) * w + x] = all[(H - 1 - (y0 + y)) * W + (x0 + x)];

        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.SetPixels32(outPix);
        tex.Apply();
        File.WriteAllBytes(png, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        Object.DestroyImmediate(src);

        AssetDatabase.ImportAsset(png, ImportAssetOptions.ForceUpdate);

        TextureImporter ti = (TextureImporter)AssetImporter.GetAtPath(png);
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = 100f;
        ti.filterMode = FilterMode.Point;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        TextureImporterSettings st = new TextureImporterSettings();
        ti.ReadTextureSettings(st);
        st.spriteAlignment = (int)SpriteAlignment.Center;
        ti.SetTextureSettings(st);
        ti.SaveAndReimport();

        Sprite boltSprite = AssetDatabase.LoadAssetAtPath<Sprite>(png);

        GameObject go = new GameObject("DroneBolt");
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = boltSprite;
        sr.sortingOrder = 5;

        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;

        CircleCollider2D cc = go.AddComponent<CircleCollider2D>();
        cc.isTrigger = true;
        cc.radius = 0.16f;
        cc.offset = new Vector2(0.28f, 0f);      // the bright head of the comet

        SandWraithBolt b = go.AddComponent<SandWraithBolt>();
        b.damage = 10f;
        b.speed = 10f;
        b.lifetime = 3.5f;

        string path = Folder + "/DroneBolt.prefab";
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);

        return prefab;
    }

    // ---------------------------------------------------------
    // CYBER NINJA NEON
    // ---------------------------------------------------------
    private static string BuildNinja()
    {
        AnimationClip idle = Clip("CyberNinja", "Idle", "Nin_idle_", Seq(9), 10f, true);
        AnimationClip run = Clip("CyberNinja", "Run", "Nin_run_", Seq(8), 14f, true);
        AnimationClip slash = Clip("CyberNinja", "EnergySlash", "Nin_slash_", Seq(7), 12f, false);
        AnimationClip dbl = Clip("CyberNinja", "DoubleSlash", "Nin_double_", Seq(7), 12f, false);
        AnimationClip dash = Clip("CyberNinja", "CyberDash", "Nin_dash_", Seq(6), 12f, false);
        AnimationClip hit = Clip("CyberNinja", "Hurt", "Nin_hit_", Seq(4), 12f, false);
        AnimationClip death = Clip("CyberNinja", "Death", "Nin_death_", Seq(4), 6f, false);

        AnimatorController c = NewController("CyberNinja");
        c.AddParameter("Move", AnimatorControllerParameterType.Bool);
        c.AddParameter("Slash", AnimatorControllerParameterType.Trigger);
        c.AddParameter("Double", AnimatorControllerParameterType.Trigger);
        c.AddParameter("Dash", AnimatorControllerParameterType.Trigger);
        c.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
        c.AddParameter("Die", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine sm = c.layers[0].stateMachine;
        AnimatorState sIdle = State(sm, "Idle", idle, 0, 0);
        AnimatorState sRun = State(sm, "Run", run, 0, 90);
        AnimatorState sSlash = State(sm, "Energy Slash", slash, 260, 0);
        AnimatorState sDouble = State(sm, "Double Slash", dbl, 260, 60);
        AnimatorState sDash = State(sm, "Cyber Dash", dash, 260, 120);
        AnimatorState sHit = State(sm, "Hurt", hit, 260, 180);
        AnimatorState sDeath = State(sm, "Death", death, 260, 240);
        sm.defaultState = sIdle;

        BoolBoth(sIdle, sRun, "Move");
        FromAny(sm, sSlash, "Slash", sIdle);
        FromAny(sm, sDouble, "Double", sIdle);
        FromAny(sm, sDash, "Dash", sIdle);
        FromAny(sm, sHit, "Hit", sIdle);
        Death(sm, sDeath);
        EditorUtility.SetDirty(c);

        // scale 2.2: a head taller than the player
        GameObject prefab = MakePrefab("CyberNinjaNeon", c, "Nin_idle_0", 2.2f, new Vector2(0.5f, 1.05f), new Vector2(0f, 0.55f),
            CyberKind.NinjaNeon, true, 75f, 16f, 3.0f, 1.5f, 14f, 4.5f, null);

        return "Cyber Ninja Neon prefab: " + AssetDatabase.GetAssetPath(prefab);
    }

    // ---------------------------------------------------------
    // CYBER COMBAT DRONE
    // ---------------------------------------------------------
    private static string BuildDrone(GameObject bolt)
    {
        AnimationClip idle = Clip("CyberDrone", "Hover", "Drn_idle_", Seq(6), 9f, true);
        AnimationClip move = Clip("CyberDrone", "Fly", "Drn_move_", Seq(7), 12f, true);
        AnimationClip plasma = Clip("CyberDrone", "PlasmaShot", "Drn_plasma_", new[] { 0, 1, 2, 3, 5 }, 10f, false);
        AnimationClip burst = Clip("CyberDrone", "BurstFire", "Drn_burst_", Seq(6), 10f, false);
        AnimationClip hit = Clip("CyberDrone", "Hurt", "Drn_hit_", Seq(5), 12f, false);
        AnimationClip death = Clip("CyberDrone", "Death", "Drn_death_", Seq(5), 8f, false);

        AnimatorController c = NewController("CyberDrone");
        c.AddParameter("Move", AnimatorControllerParameterType.Bool);
        c.AddParameter("Shoot", AnimatorControllerParameterType.Trigger);
        c.AddParameter("Burst", AnimatorControllerParameterType.Trigger);
        c.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
        c.AddParameter("Die", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine sm = c.layers[0].stateMachine;
        AnimatorState sIdle = State(sm, "Hover", idle, 0, 0);
        AnimatorState sMove = State(sm, "Fly", move, 0, 90);
        AnimatorState sShoot = State(sm, "Plasma Shot", plasma, 260, 0);
        AnimatorState sBurst = State(sm, "Burst Fire", burst, 260, 60);
        AnimatorState sHit = State(sm, "Hurt", hit, 260, 120);
        AnimatorState sDeath = State(sm, "Death", death, 260, 180);
        sm.defaultState = sIdle;

        BoolBoth(sIdle, sMove, "Move");
        FromAny(sm, sShoot, "Shoot", sIdle);
        FromAny(sm, sBurst, "Burst", sIdle);
        FromAny(sm, sHit, "Hit", sIdle);
        Death(sm, sDeath);
        EditorUtility.SetDirty(c);

        // scale 2.4: bigger than the player
        GameObject prefab = MakePrefab("CyberCombatDrone", c, "Drn_idle_0", 2.4f, new Vector2(0.95f, 0.8f), new Vector2(0f, 0.55f),
            CyberKind.CombatDrone, false, 45f, 10f, 12f, 2.2f, 16f, 4.0f, bolt);

        return "Cyber Combat Drone prefab: " + AssetDatabase.GetAssetPath(prefab);
    }

    // ---------------------------------------------------------
    // helpers
    // ---------------------------------------------------------
    private static int[] Seq(int n)
    {
        int[] a = new int[n];
        for (int i = 0; i < n; i++) a[i] = i;
        return a;
    }

    private static AnimationClip Clip(string monster, string clipName, string prefix, int[] frames, float fps, bool loop)
    {
        string path = Folder + "/" + monster + "_" + clipName + ".anim";
        AssetDatabase.DeleteAsset(path);

        AnimationClip clip = new AnimationClip();
        clip.frameRate = fps;

        ObjectReferenceKeyframe[] keys = new ObjectReferenceKeyframe[frames.Length];

        for (int i = 0; i < frames.Length; i++)
        {
            keys[i] = new ObjectReferenceKeyframe();
            keys[i].time = i / fps;
            keys[i].value = sprites[prefix + frames[i]];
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
        Vector2 boxSize, Vector2 boxOffset, CyberKind kind, bool grounded,
        float health, float damage, float attackRange, float cooldown, float detection, float walkSpeed, GameObject bolt)
    {
        GameObject go = new GameObject(name);
        go.transform.localScale = new Vector3(scale, scale, 1f);
        go.tag = "Enemy";
        go.layer = LayerMask.NameToLayer("Enemy");

        // the pictures have their pivot at the feet, so the ninja stands exactly on the ground
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprites[firstSprite];
        sr.sortingOrder = 2;

        Animator animator = go.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;

        Rigidbody2D body = go.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Dynamic;
        body.gravityScale = grounded ? 3f : 0f;
        body.constraints = RigidbodyConstraints2D.FreezeRotation;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.size = boxSize;
        box.offset = boxOffset;

        CyberEnemyAI ai = go.AddComponent<CyberEnemyAI>();
        ai.kind = kind;
        ai.animator = animator;
        ai.spriteRenderer = sr;
        ai.maxHealth = health;
        ai.damage = damage;
        ai.attackRange = attackRange;
        ai.attackCooldown = cooldown;
        ai.detectionRange = detection;
        ai.walkSpeed = walkSpeed;

        if (bolt != null)
            ai.boltPrefab = bolt;

        go.AddComponent<EnemyHealthBar>();

        string path = Folder + "/" + name + ".prefab";
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);

        return prefab;
    }
}
