using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;

// Slices the Grave Knight / Coffin Mimic / Soul Lantern sheets and builds their clips, controllers and prefabs.
public static partial class GraveEnemyBuilder
{
    private const string Root = "Assets/Assets2/SkyEnemies/";

    public static float KnightBase = 2.75f;
    public static float MimicBase = 3.4f;
    public static float LanternBase = 2.0f;

    // pivots: f = foot (weight centre x, bottom), c = weight centre, l = centre of the left 92 px (lantern with a beam), m = middle
    private class F
    {
        public string name; public int id = -1; public int[] rect; public char piv; public int pivX = -1;
        public F(string n, int i, char p) { name = n; id = i; piv = p; }
        public F(string n, int[] r, char p) { name = n; rect = r; piv = p; }
    }

    private static void Ids(List<F> l, string prefix, char piv, params int[] ids)
    {
        for (int i = 0; i < ids.Length; i++) l.Add(new F(prefix + i, ids[i], piv));
    }

    // ---------------------------------------------------------
    // FRAME TABLES
    // ---------------------------------------------------------
    private static List<F> Knight()
    {
        List<F> l = new List<F>();
        Ids(l, "gk_idle_", 'f', 2, 3, 4, 5, 6, 7, 8);
        l.Add(new F("gk_walk_0", 9, 'f')); l.Add(new F("gk_walk_1", 10, 'f')); l.Add(new F("gk_walk_2", 11, 'f'));
        l.Add(new F("gk_walk_3", 12, 'f')); l.Add(new F("gk_walk_4", 13, 'f'));
        l.Add(new F("gk_walk_5", new int[] { 1230, 58, 1315, 202 }, 'f'));
        l.Add(new F("gk_walk_6", new int[] { 1315, 58, 1420, 202 }, 'f'));
        l.Add(new F("gk_walk_7", 15, 'f'));
        l.Add(new F("gk_slash_0", 19, 'f')); l.Add(new F("gk_slash_1", 20, 'f'));
        l.Add(new F("gk_slash_2", new int[] { 268, 280, 386, 408 }, 'f'));
        l.Add(new F("gk_slash_3", 25, 'f')); l.Add(new F("gk_slash_4", 21, 'f'));
        l.Add(new F("gk_slash_5", new int[] { 622, 286, 700, 414 }, 'f'));
        l.Add(new F("gk_heavy_0", 22, 'f'));
        l.Add(new F("gk_heavy_1", new int[] { 815, 256, 935, 420 }, 'f'));
        l.Add(new F("gk_heavy_2", 27, 'f')); l.Add(new F("gk_heavy_3", 18, 'f')); l.Add(new F("gk_heavy_4", 23, 'f'));
        l.Add(new F("gk_heavy_5", 28, 'f')); l.Add(new F("gk_heavy_6", 29, 'f'));
        Ids(l, "gk_guard_", 'f', 36, 37, 31, 32, 33);
        Ids(l, "gk_hurt_", 'f', 38, 39, 40, 41);
        Ids(l, "gk_death_", 'f', 42, 43, 45, 46, 48, 47);
        l.Add(new F("gk_fx_slash", 52, 'm')); l.Add(new F("gk_fx_heavy", 50, 'm')); l.Add(new F("gk_fx_impact", 53, 'm'));
        l.Add(new F("gk_fx_shock", 55, 'm')); l.Add(new F("gk_fx_burst", 56, 'm')); l.Add(new F("gk_fx_fire", new int[] { 1206, 714, 1294, 800 }, 'm'));
        l.Add(new F("gk_fx_shield", 61, 'm'));
        return l;
    }

    private static List<F> Mimic()
    {
        List<F> l = new List<F>();
        Ids(l, "cm_idle_", 'f', 3, 4, 16, 7, 9);
        l.Add(new F("cm_idle_5", new int[] { 551, 60, 652, 174 }, 'f')); l.Add(new F("cm_idle_6", 11, 'f'));
        Ids(l, "cm_wake_", 'f', 17, 12, 2, 13, 14, 15, 18);
        l.Add(new F("cm_hop_0", 25, 'f'));
        l.Add(new F("cm_hop_1", new int[] { 126, 240, 212, 332 }, 'f'));
        l.Add(new F("cm_hop_2", new int[] { 212, 222, 302, 310 }, 'f'));
        l.Add(new F("cm_hop_3", 27, 'f')); l.Add(new F("cm_hop_4", 28, 'f')); l.Add(new F("cm_hop_5", 29, 'f'));
        l.Add(new F("cm_slam_0", 32, 'f')); l.Add(new F("cm_slam_1", 22, 'f')); l.Add(new F("cm_slam_2", 23, 'f'));
        F slam3 = new F("cm_slam_3", new int[] { 1040, 238, 1312, 370 }, 'f'); slam3.pivX = 1135; l.Add(slam3);
        l.Add(new F("cm_slam_4", 30, 'f')); l.Add(new F("cm_slam_5", 33, 'f'));
        l.Add(new F("cm_lunge_0", 45, 'f'));
        l.Add(new F("cm_lunge_1", new int[] { 124, 438, 220, 514 }, 'f'));
        l.Add(new F("cm_lunge_2", new int[] { 220, 438, 318, 514 }, 'f'));
        l.Add(new F("cm_lunge_3", new int[] { 325, 444, 426, 526 }, 'f'));
        l.Add(new F("cm_lunge_4", new int[] { 426, 444, 562, 526 }, 'f'));
        l.Add(new F("cm_lunge_5", new int[] { 562, 444, 675, 526 }, 'f'));
        l.Add(new F("cm_lunge_6", 47, 'f'));
        Ids(l, "cm_burst_", 'f', 38, 39, 40, 41, 52, 53);
        Ids(l, "cm_hurt_", 'f', 61, 62, 65, 63, 66, 67);
        Ids(l, "cm_death_", 'f', 68, 56, 64, 70, 72, 74);
        l.Add(new F("cm_fx_bone", 96, 'm')); l.Add(new F("cm_fx_dust", 127, 'm')); l.Add(new F("cm_fx_slam", 93, 'm'));
        return l;
    }

    private static List<F> Lantern()
    {
        List<F> l = new List<F>();
        l.Add(new F("sl_idle_0", 3, 'c'));
        l.Add(new F("sl_idle_1", new int[] { 134, 44, 234, 210 }, 'c'));
        l.Add(new F("sl_idle_2", new int[] { 234, 44, 333, 210 }, 'c'));
        l.Add(new F("sl_idle_3", new int[] { 333, 44, 424, 210 }, 'c'));
        l.Add(new F("sl_idle_4", 5, 'c')); l.Add(new F("sl_idle_5", 6, 'c')); l.Add(new F("sl_idle_6", 7, 'c'));
        l.Add(new F("sl_hurt_0", 8, 'c'));
        l.Add(new F("sl_hurt_1", new int[] { 854, 64, 926, 210 }, 'c'));
        l.Add(new F("sl_hurt_2", new int[] { 926, 64, 998, 210 }, 'c'));
        l.Add(new F("sl_hurt_3", 10, 'c')); l.Add(new F("sl_hurt_4", 11, 'c'));
        Ids(l, "sl_death_", 'c', 12, 13, 17, 15, 16);
        l.Add(new F("sl_bolt_0", 22, 'c')); l.Add(new F("sl_bolt_1", 19, 'c'));
        l.Add(new F("sl_bolt_2", new int[] { 258, 280, 354, 428 }, 'c'));
        l.Add(new F("sl_bolt_3", new int[] { 354, 280, 452, 428 }, 'c'));
        l.Add(new F("sl_bolt_4", 24, 'c'));
        l.Add(new F("sl_triple_0", 25, 'c')); l.Add(new F("sl_triple_1", 26, 'c'));
        l.Add(new F("sl_triple_2", 21, 'l')); l.Add(new F("sl_triple_3", 27, 'c'));
        l.Add(new F("sl_drain_0", 37, 'c')); l.Add(new F("sl_drain_1", 38, 'c')); l.Add(new F("sl_drain_2", 39, 'l'));
        l.Add(new F("sl_drain_3", 40, 'c')); l.Add(new F("sl_drain_4", 41, 'c')); l.Add(new F("sl_drain_5", 42, 'c'));
        Ids(l, "sl_teleout_", 'c', 43, 44, 45, 46);
        Ids(l, "sl_telein_", 'c', 48, 49, 50);
        l.Add(new F("sl_fx_bolt", 30, 'm')); l.Add(new F("sl_fx_impact", 65, 'm')); l.Add(new F("sl_fx_beam", 64, 'm'));
        return l;
    }

    public static string SliceAll()
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine(Slice("GraveKnight", Knight()));
        sb.AppendLine(Slice("CoffinMimic", Mimic()));
        sb.AppendLine(Slice("SoulLantern", Lantern()));
        return sb.ToString();
    }

    private static string Slice(string sheet, List<F> frames)
    {
        string path = SkyEnemyTools.SheetPath(sheet);
        int W, H;
        Color32[] px = SkyEnemyTools.ReadPixels(path, out W, out H);
        List<int[]> comps = SkyEnemyTools.Components(sheet, 1, 40);

        TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Multiple;
        ti.spritePixelsPerUnit = 100f;
        ti.filterMode = FilterMode.Bilinear;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.maxTextureSize = 2048;
        ti.SaveAndReimport();

        SpriteDataProviderFactories fac = new SpriteDataProviderFactories();
        fac.Init();
        ISpriteEditorDataProvider dp = fac.GetSpriteEditorDataProviderFromObject(ti);
        dp.InitSpriteEditorDataProvider();

        List<SpriteRect> rects = new List<SpriteRect>();
        List<SpriteNameFileIdPair> pairs = new List<SpriteNameFileIdPair>();
        StringBuilder sb = new StringBuilder();
        sb.AppendLine("== " + sheet);

        foreach (F f in frames)
        {
            int x0, y0, x1, y1;
            if (f.id >= 0) { int[] c = comps[f.id]; x0 = c[0]; y0 = c[1]; x1 = c[0] + c[2]; y1 = c[1] + c[3]; }
            else { x0 = f.rect[0]; y0 = f.rect[1]; x1 = f.rect[2]; y1 = f.rect[3]; }

            int bx0 = W, by0 = H, bx1 = 0, by1 = 0;
            for (int y = y0; y < y1 && y < H; y++)
                for (int x = x0; x < x1 && x < W; x++)
                {
                    if (px[(H - 1 - y) * W + x].a == 0) continue;
                    if (x < bx0) bx0 = x; if (x > bx1) bx1 = x; if (y < by0) by0 = y; if (y > by1) by1 = y;
                }

            if (bx1 < bx0) { sb.AppendLine("EMPTY " + f.name); continue; }

            int w = bx1 - bx0 + 1, h = by1 - by0 + 1;

            // weight centre of the part that sets the pivot
            int cx1 = f.piv == 'l' ? Mathf.Min(bx1, bx0 + 91) : bx1;
            double sx = 0, sy = 0, sw = 0;
            for (int y = f.piv == 'b' ? Mathf.Max(by0, by1 - 9) : by0; y <= by1; y++)
                for (int x = bx0; x <= cx1; x++)
                {
                    int a = px[(H - 1 - y) * W + x].a;
                    if (a == 0) continue;
                    sx += x * (double)a; sy += y * (double)a; sw += a;
                }

            float p0, p1;
            if (f.piv == 'f' || f.piv == 'b') { p0 = f.pivX >= 0 ? (float)((f.pivX - bx0 + 0.5) / w) : (float)((sx / sw - bx0 + 0.5) / w); p1 = 0f; }
            else if (f.piv == 'c' || f.piv == 'l') { p0 = (float)((sx / sw - bx0 + 0.5) / w); p1 = (float)(1.0 - (sy / sw - by0 + 0.5) / h); }
            else { p0 = 0.5f; p1 = 0.5f; }

            SpriteRect r = new SpriteRect();
            r.name = f.name;
            r.spriteID = GUID.Generate();
            r.rect = new Rect(bx0, H - 1 - by1, w, h);
            r.alignment = SpriteAlignment.Custom;
            r.pivot = new Vector2(p0, p1);
            rects.Add(r);
            pairs.Add(new SpriteNameFileIdPair(r.name, r.spriteID));
            sb.AppendLine(f.name + " " + w + "x" + h);
        }

        dp.SetSpriteRects(rects.ToArray());
        dp.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(pairs);
        dp.Apply();
        ti.SaveAndReimport();
        return sb.ToString();
    }

    // ---------------------------------------------------------
    // CLIPS
    // ---------------------------------------------------------
    private class Clip
    {
        public string name; public string[] frames; public float fps; public bool loop; public float scale;
        public Clip(string n, string prefix, float fps, bool loop, float scale, params int[] idx)
        {
            name = n; this.fps = fps; this.loop = loop; this.scale = scale;
            frames = new string[idx.Length];
            for (int i = 0; i < idx.Length; i++) frames[i] = prefix + idx[i];
        }
    }

    private static int[] R(int n) { int[] a = new int[n]; for (int i = 0; i < n; i++) a[i] = i; return a; }

    private static List<Clip> KnightClips()
    {
        float b = KnightBase; List<Clip> l = new List<Clip>();
        l.Add(new Clip("gk_Idle", "gk_idle_", 8f, true, b, R(7)));
        l.Add(new Clip("gk_Walk", "gk_walk_", 10f, true, b, R(8)));
        l.Add(new Clip("gk_Slash", "gk_slash_", 12f, false, b, R(6)));
        l.Add(new Clip("gk_Heavy", "gk_heavy_", 10f, false, b, R(7)));
        l.Add(new Clip("gk_Guard", "gk_guard_", 8f, false, b, R(5)));
        l.Add(new Clip("gk_Hurt", "gk_hurt_", 12f, false, b, R(4)));
        l.Add(new Clip("gk_Death", "gk_death_", 8f, false, b, R(6)));
        return l;
    }

    private static List<Clip> MimicClips()
    {
        float b = MimicBase; List<Clip> l = new List<Clip>();
        l.Add(new Clip("cm_Idle", "cm_idle_", 8f, true, b, R(7)));
        l.Add(new Clip("cm_Wake", "cm_wake_", 10f, false, b, R(7)));
        l.Add(new Clip("cm_Hop", "cm_hop_", 12f, true, b, R(6)));
        l.Add(new Clip("cm_Slam", "cm_slam_", 7.5f, false, b, R(6)));
        l.Add(new Clip("cm_Lunge", "cm_lunge_", 12f, false, b, R(7)));
        l.Add(new Clip("cm_Burst", "cm_burst_", 10f, false, b, R(6)));
        l.Add(new Clip("cm_Hurt", "cm_hurt_", 12f, false, b, R(6)));
        l.Add(new Clip("cm_Death", "cm_death_", 8f, false, b, R(6)));
        return l;
    }

    private static List<Clip> LanternClips()
    {
        float b = LanternBase; List<Clip> l = new List<Clip>();
        l.Add(new Clip("sl_Idle", "sl_idle_", 8f, true, b, R(7)));
        l.Add(new Clip("sl_Hurt", "sl_hurt_", 12f, false, b, R(5)));
        l.Add(new Clip("sl_Death", "sl_death_", 8f, false, b, R(5)));
        l.Add(new Clip("sl_Bolt", "sl_bolt_", 10f, false, b, R(5)));
        l.Add(new Clip("sl_Triple", "sl_triple_", 10f, false, b, R(4)));
        l.Add(new Clip("sl_Drain", "sl_drain_", 8f, false, b, 0, 1, 2, 2, 2, 2, 2, 3, 4, 5));
        l.Add(new Clip("sl_TeleOut", "sl_teleout_", 10f, false, b, R(4)));
        l.Add(new Clip("sl_TeleIn", "sl_telein_", 10f, false, b, R(3)));
        return l;
    }

    public static string BuildAll()
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine(Build("GraveKnight", KnightClips()));
        sb.AppendLine(Build("CoffinMimic", MimicClips()));
        sb.AppendLine(Build("SoulLantern", LanternClips()));
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return sb.ToString();
    }

    private static Dictionary<string, Sprite> Load(string sheet)
    {
        Dictionary<string, Sprite> d = new Dictionary<string, Sprite>();
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(SkyEnemyTools.SheetPath(sheet)))
        { Sprite s = o as Sprite; if (s != null) d[s.name] = s; }
        return d;
    }

    // Grave Knight and Coffin Mimic each have their own folder: Assets/Assets2/Enemies/<Name>/{Prefab,Animations,Sprites}
    private static bool Own(string sheet) { return sheet == "GraveKnight" || sheet == "CoffinMimic" || sheet == "JaguarWarrior" || sheet == "TempleGuardian" || sheet == "BogCrawler" || sheet == "LavaTurtle" || sheet == "LavaSerpent"; }
    private static string AnimDir(string sheet) { return Own(sheet) ? "Assets/Assets2/Enemies/" + sheet + "/Animations/" : Root + "Animations/"; }
    private static string PrefabDir(string sheet) { return Own(sheet) ? "Assets/Assets2/Enemies/" + sheet + "/Prefab/" : Root + "Prefabs/"; }

    private static void EnsureFolder(string path)
    {
        if (!AssetDatabase.IsValidFolder(path))
        {
            string parent = Path.GetDirectoryName(path).Replace("\\", "/");
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }

    private static string Build(string sheet, List<Clip> clips)
    {
        StringBuilder sb = new StringBuilder();
        Dictionary<string, Sprite> sprites = Load(sheet);
        EnsureFolder(AnimDir(sheet).TrimEnd('/'));

        string ctrlPath = AnimDir(sheet) + sheet + ".controller";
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
                k.time = i / c.fps; k.value = s; keys.Add(k);
            }

            ObjectReferenceKeyframe last = new ObjectReferenceKeyframe();
            last.time = c.frames.Length / c.fps; last.value = keys[keys.Count - 1].value; keys.Add(last);

            EditorCurveBinding bind = new EditorCurveBinding();
            bind.type = typeof(SpriteRenderer); bind.path = ""; bind.propertyName = "m_Sprite";
            AnimationUtility.SetObjectReferenceCurve(clip, bind, keys.ToArray());

            string[] axes = { "m_LocalScale.x", "m_LocalScale.y", "m_LocalScale.z" };
            for (int a = 0; a < 3; a++)
            {
                AnimationCurve curve = new AnimationCurve();
                curve.AddKey(new Keyframe(0f, a == 2 ? 1f : c.scale));
                curve.AddKey(new Keyframe(c.frames.Length / c.fps, a == 2 ? 1f : c.scale));
                for (int i = 0; i < curve.length; i++)
                {
                    AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.Constant);
                    AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.Constant);
                }
                clip.SetCurve("", typeof(Transform), axes[a], curve);
            }

            AnimationClipSettings st = AnimationUtility.GetAnimationClipSettings(clip);
            st.loopTime = c.loop;
            AnimationUtility.SetAnimationClipSettings(clip, st);

            string clipPath = AnimDir(sheet) + c.name + ".anim";
            AssetDatabase.DeleteAsset(clipPath);
            AssetDatabase.CreateAsset(clip, clipPath);
            ctrl.AddMotion(clip);
            sb.AppendLine("clip " + c.name + " frames=" + c.frames.Length + " loop=" + c.loop);
        }

        EditorUtility.SetDirty(ctrl);
        AssetDatabase.SaveAssets();
        return sb.ToString();
    }

    // ---------------------------------------------------------
    // PREFABS
    // ---------------------------------------------------------
    private static Sprite One(Dictionary<string, Sprite> d, string n) { Sprite s; d.TryGetValue(n, out s); return s; }

    public static string BuildPrefabs()
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine(Prefab("GraveKnight", GraveEnemyAI.Kind.Knight));
        sb.AppendLine(Prefab("CoffinMimic", GraveEnemyAI.Kind.Mimic));
        sb.AppendLine(Prefab("SoulLantern", GraveEnemyAI.Kind.Lantern));
        AssetDatabase.SaveAssets();
        return sb.ToString();
    }

    private static string Prefab(string sheet, GraveEnemyAI.Kind kind)
    {
        Dictionary<string, Sprite> sp = Load(sheet);
        EnsureFolder(PrefabDir(sheet).TrimEnd('/'));
        string path = PrefabDir(sheet) + sheet + ".prefab";
        bool lantern = kind == GraveEnemyAI.Kind.Lantern;

        GameObject root = new GameObject(sheet);
        root.tag = "Enemy";
        root.layer = LayerMask.NameToLayer("Enemy");

        Rigidbody2D rb = root.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = lantern ? 0f : 3f;
        rb.mass = 6f;
        rb.linearDamping = 0f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        PhysicsMaterial2D mat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>("Assets/Assets2/Ignivar/Prefab/IgnivarBody.physicsMaterial2D");

        CapsuleCollider2D cap = root.AddComponent<CapsuleCollider2D>();
        cap.direction = CapsuleDirection2D.Vertical;
        cap.sharedMaterial = mat;

        string idleSprite;
        float baseScale;

        if (kind == GraveEnemyAI.Kind.Knight) { cap.size = new Vector2(2.2f, 3.9f); cap.offset = new Vector2(0f, 1.95f); idleSprite = "gk_idle_0"; baseScale = KnightBase; }
        else if (kind == GraveEnemyAI.Kind.Mimic) { cap.size = new Vector2(3.0f, 2.9f); cap.offset = new Vector2(0f, 1.45f); idleSprite = "cm_idle_0"; baseScale = MimicBase; }
        else { cap.size = new Vector2(1.6f, 3.0f); cap.offset = Vector2.zero; idleSprite = "sl_idle_0"; baseScale = LanternBase; }

        GameObject gfx = new GameObject("Graphics");
        gfx.transform.SetParent(root.transform, false);
        gfx.transform.localScale = new Vector3(baseScale, baseScale, 1f);
        SpriteRenderer sr = gfx.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 5;
        sr.sprite = One(sp, idleSprite);
        Animator an = gfx.AddComponent<Animator>();
        an.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(AnimDir(sheet) + sheet + ".controller");

        GraveEnemyAI ai = root.AddComponent<GraveEnemyAI>();
        ai.kind = kind;
        ai.animator = an;
        ai.sprite = sr;

        if (kind == GraveEnemyAI.Kind.Knight)
        {
            ai.maxHealth = 120f; ai.detectionRange = 14f; ai.moveSpeed = 2.4f; ai.attackRange = 2.9f; ai.attackCooldown = 1.6f;
            ai.fxSlash = One(sp, "gk_fx_slash"); ai.fxHeavy = One(sp, "gk_fx_heavy"); ai.fxImpact = One(sp, "gk_fx_impact");
            ai.fxShock = One(sp, "gk_fx_shock"); ai.fxBurst = One(sp, "gk_fx_burst"); ai.fxFire = One(sp, "gk_fx_fire");
            ai.fxGuard = One(sp, "gk_fx_shield");
        }
        else if (kind == GraveEnemyAI.Kind.Mimic)
        {
            ai.maxHealth = 90f; ai.detectionRange = 7f; ai.moveSpeed = 4.2f; ai.attackRange = 3.0f; ai.attackCooldown = 1.8f;
            ai.fxBone = One(sp, "cm_fx_bone"); ai.fxDust = One(sp, "cm_fx_dust"); ai.fxSlam = One(sp, "cm_fx_slam");
        }
        else
        {
            ai.maxHealth = 70f; ai.detectionRange = 18f; ai.moveSpeed = 3.0f; ai.preferredDistance = 7f; ai.hoverHeight = 2.8f; ai.attackCooldown = 2.2f;
            ai.fxBolt = One(sp, "sl_fx_bolt"); ai.fxBoltImpact = One(sp, "sl_fx_impact"); ai.fxBeam = One(sp, "sl_fx_beam");
        }

        AssignClassicFx(ai, kind, sp);
        root.AddComponent<EnemyHealthBar>();
        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return "prefab " + path + " saved=" + (saved != null);
    }
}
