using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Builds the animation clips, controllers and prefabs of the Level 7 sky enemies.
// The picture size is set by every clip (m_LocalScale), so the body keeps
// the same size in every animation.
public static class SkyEnemyBuilder
{
    private const string Root = "Assets/Assets2/SkyEnemies/";

    private class Clip
    {
        public string name; public string[] frames; public float fps; public bool loop; public float[] scales;
        public Clip(string n, string[] f, float fps, bool loop, float scale)
        {
            name = n; frames = f; this.fps = fps; this.loop = loop;
            scales = new float[f.Length];
            for (int i = 0; i < f.Length; i++) scales[i] = scale;
        }
    }

    private static string[] Seq(string prefix, params int[] idx)
    {
        string[] s = new string[idx.Length];
        for (int i = 0; i < idx.Length; i++) s[i] = prefix + idx[i];
        return s;
    }

    private static string[] Range(string prefix, int count)
    {
        string[] s = new string[count];
        for (int i = 0; i < count; i++) s[i] = prefix + i;
        return s;
    }

    // ---------------------------------------------------------
    // SKY SENTINEL  (idle size = base 2.1; the others are matched to it)
    // ---------------------------------------------------------
    public static float SentinelBase = 3.2f;

    private static List<Clip> SentinelClips()
    {
        float b = SentinelBase;
        List<Clip> l = new List<Clip>();
        l.Add(new Clip("sk_Idle", Range("sk_idle_", 6), 8f, true, b));
        l.Add(new Clip("sk_Float", Range("sk_float_", 6), 10f, true, b));
        l.Add(new Clip("sk_Bolt", Range("sk_bolt_", 5), 10f, false, b * 1.22f));
        l.Add(new Clip("sk_Beam", Seq("sk_beam_", 0, 0, 0, 1, 1, 1, 2, 2, 2, 3, 3, 4, 5), 12f, false, b * 1.14f));
        l.Add(new Clip("sk_Barrage", Range("sk_barrage_", 7), 9f, false, b * 1.21f));
        l.Add(new Clip("sk_Barrier", Range("sk_barrier_", 6), 9f, false, b * 1.28f));
        l.Add(new Clip("sk_Hurt", Range("sk_hurt_", 5), 16f, false, b * 1.44f));
        l.Add(new Clip("sk_Death", Range("sk_death_", 5), 8f, false, b * 1.40f));
        return l;
    }

    // ---------------------------------------------------------
    // STORM HARPY  (base 2.0)
    // ---------------------------------------------------------
    public static float HarpyBase = 3.6f;

    private static List<Clip> HarpyClips()
    {
        float b = HarpyBase;
        List<Clip> l = new List<Clip>();
        l.Add(new Clip("hp_Idle", Range("hp_idle_", 7), 10f, true, b));
        l.Add(new Clip("hp_Fly", Range("hp_fly_", 7), 12f, true, b));
        l.Add(new Clip("hp_Slash", Range("hp_slash_", 6), 12f, false, b));
        l.Add(new Clip("hp_Dive", Range("hp_dive_", 8), 12f, false, b));
        l.Add(new Clip("hp_Thunder", Range("hp_thunder_", 5), 10f, false, b));

        Clip retreat = new Clip("hp_Retreat", new string[] { "hp_retreat_0", "hp_fly_0", "hp_fly_1", "hp_fly_2", "hp_fly_3" }, 12f, false, b);
        retreat.scales[0] = b * 1.4f;
        l.Add(retreat);

        l.Add(new Clip("hp_Hurt", Range("hp_hurt_", 4), 14f, false, b * 1.12f));
        l.Add(new Clip("hp_Death", Range("hp_death_", 4), 8f, false, b * 1.12f));
        return l;
    }

    public static string BuildAll()
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine(Build("SkySentinel", "sk_", SentinelClips()));
        sb.AppendLine(Build("StormHarpy", "hp_", HarpyClips()));
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return sb.ToString();
    }

    private static Dictionary<string, Sprite> LoadSprites(string sheet)
    {
        Dictionary<string, Sprite> d = new Dictionary<string, Sprite>();
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(SkyEnemyTools.Dir + sheet + "_clean.png"))
        {
            Sprite s = o as Sprite;
            if (s != null) d[s.name] = s;
        }
        return d;
    }

    private static void EnsureFolder(string path)
    {
        if (!AssetDatabase.IsValidFolder(path))
        {
            string parent = Path.GetDirectoryName(path).Replace("\\", "/");
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }

    private static string Build(string sheet, string prefix, List<Clip> clips)
    {
        StringBuilder sb = new StringBuilder();
        Dictionary<string, Sprite> sprites = LoadSprites(sheet);
        EnsureFolder(Root + "Animations");
        EnsureFolder(Root + "Prefabs");

        string ctrlPath = Root + "Animations/" + sheet + ".controller";
        AssetDatabase.DeleteAsset(ctrlPath);
        AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);

        foreach (Clip c in clips)
        {
            AnimationClip clip = new AnimationClip();
            clip.name = c.name;
            clip.frameRate = 60f;

            List<ObjectReferenceKeyframe> keys = new List<ObjectReferenceKeyframe>();
            for (int i = 0; i < c.frames.Length; i++)
            {
                Sprite s;
                if (!sprites.TryGetValue(c.frames[i], out s)) { sb.AppendLine("MISSING " + c.frames[i]); continue; }
                ObjectReferenceKeyframe k = new ObjectReferenceKeyframe();
                k.time = i / c.fps;
                k.value = s;
                keys.Add(k);
            }

            // a last key so the final picture is shown for a whole frame
            ObjectReferenceKeyframe last = new ObjectReferenceKeyframe();
            last.time = c.frames.Length / c.fps;
            last.value = keys[keys.Count - 1].value;
            keys.Add(last);

            EditorCurveBinding sb2 = new EditorCurveBinding();
            sb2.type = typeof(SpriteRenderer);
            sb2.path = "";
            sb2.propertyName = "m_Sprite";
            AnimationUtility.SetObjectReferenceCurve(clip, sb2, keys.ToArray());

            // constant picture size (per frame, stepped)
            string[] axes = { "m_LocalScale.x", "m_LocalScale.y", "m_LocalScale.z" };
            for (int a = 0; a < 3; a++)
            {
                AnimationCurve curve = new AnimationCurve();
                for (int i = 0; i < c.frames.Length; i++)
                    curve.AddKey(new Keyframe(i / c.fps, a == 2 ? 1f : c.scales[i]));
                curve.AddKey(new Keyframe(c.frames.Length / c.fps, a == 2 ? 1f : c.scales[c.frames.Length - 1]));

                for (int i = 0; i < curve.length; i++)
                {
                    AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.Constant);
                    AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.Constant);
                }

                clip.SetCurve("", typeof(Transform), axes[a], curve);
            }

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = c.loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            string clipPath = Root + "Animations/" + c.name + ".anim";
            AssetDatabase.DeleteAsset(clipPath);
            AssetDatabase.CreateAsset(clip, clipPath);
            ctrl.AddMotion(clip);
            sb.AppendLine("clip " + c.name + " frames=" + c.frames.Length + " fps=" + c.fps + " loop=" + c.loop);
        }

        EditorUtility.SetDirty(ctrl);
        AssetDatabase.SaveAssets();
        sb.AppendLine("controller states: " + ctrl.layers[0].stateMachine.states.Length);
        return sb.ToString();
    }

    private static Sprite[] Pick(Dictionary<string, Sprite> d, string prefix, int count)
    {
        Sprite[] r = new Sprite[count];
        for (int i = 0; i < count; i++) d.TryGetValue(prefix + i, out r[i]);
        return r;
    }

    private static Sprite One(Dictionary<string, Sprite> d, string name)
    {
        Sprite s;
        d.TryGetValue(name, out s);
        return s;
    }

    public static string BuildPrefabs()
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine(Prefab("SkySentinel", SkyEnemyAI.Kind.Sentinel));
        sb.AppendLine(Prefab("StormHarpy", SkyEnemyAI.Kind.Harpy));
        AssetDatabase.SaveAssets();
        return sb.ToString();
    }

    private static string Prefab(string sheet, SkyEnemyAI.Kind kind)
    {
        Dictionary<string, Sprite> sp = LoadSprites(sheet);
        bool sentinel = kind == SkyEnemyAI.Kind.Sentinel;
        string path = Root + "Prefabs/" + sheet + ".prefab";

        GameObject root = new GameObject(sheet);
        root.tag = "Enemy";
        root.layer = LayerMask.NameToLayer("Enemy");

        Rigidbody2D rb = root.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 0f;
        rb.mass = 5f;
        rb.linearDamping = 0f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        CapsuleCollider2D col = root.AddComponent<CapsuleCollider2D>();
        col.size = sentinel ? new Vector2(2.3f, 4.2f) : new Vector2(2.1f, 3.5f);
        col.direction = CapsuleDirection2D.Vertical;
        col.sharedMaterial = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>("Assets/Assets2/Ignivar/Prefab/IgnivarBody.physicsMaterial2D");

        GameObject gfx = new GameObject("Graphics");
        gfx.transform.SetParent(root.transform, false);
        float b = sentinel ? SentinelBase : HarpyBase;
        gfx.transform.localScale = new Vector3(b, b, 1f);
        SpriteRenderer sr = gfx.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 5;
        sr.sprite = One(sp, sentinel ? "sk_idle_0" : "hp_idle_0");
        Animator an = gfx.AddComponent<Animator>();
        an.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Root + "Animations/" + sheet + ".controller");

        SkyEnemyAI ai = root.AddComponent<SkyEnemyAI>();
        ai.kind = kind;
        ai.animator = an;
        ai.sprite = sr;

        if (sentinel)
        {
            ai.maxHealth = 90f;
            ai.detectionRange = 20f;
            ai.moveSpeed = 2.8f;
            ai.preferredDistance = 7f;
            ai.hoverHeight = 3.8f;
            ai.attackCooldown = 2.6f;
            ai.boltSprite = One(sp, "sk_fx_bolt");
            ai.impactSprite = One(sp, "sk_fx_impact");
            ai.orbSprite = One(sp, "sk_fx_orb_2");
            ai.sparkSprite = One(sp, "sk_fx_orb_3");
            ai.beamSprite = One(sp, "sk_fx_beam");
            ai.beamRingSprite = One(sp, "sk_fx_beamring");
            ai.pulseFrames = Pick(sp, "sk_fx_pulse_", 5);
        }
        else
        {
            ai.maxHealth = 50f;
            ai.detectionRange = 18f;
            ai.moveSpeed = 4.5f;
            ai.preferredDistance = 6f;
            ai.hoverHeight = 3.3f;
            ai.attackCooldown = 2.0f;
            ai.slashFrames = Pick(sp, "hp_fx_slash_", 6);
            ai.lightningFrames = Pick(sp, "hp_fx_dive_", 6);
            ai.featherSprite = One(sp, "hp_fx_feather");
            ai.impactSprite = One(sp, "hp_fx_spark");
            ai.sparkSprite = One(sp, "hp_fx_puff");
            ai.gustFrames = Pick(sp, "hp_fx_gust_", 6);
        }

        root.AddComponent<EnemyHealthBar>();

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return "prefab " + path + " saved=" + (saved != null);
    }
}
