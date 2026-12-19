using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;

// Slices the Cloud Griffin sheet, builds its clips / controller / prefab.
public static class GriffinBuilder
{
    private const string Root = "Assets/Assets2/SkyEnemies/";
    private const string Sheet = "CloudGriffin";
    public static float Base = 2.4f;

    private class F
    {
        public string name; public int id = -1; public int[] rect; public char piv;
        public F(string n, int i, char p) { name = n; id = i; piv = p; }
        public F(string n, int[] r, char p) { name = n; rect = r; piv = p; }
    }

    private static List<F> Frames()
    {
        List<F> l = new List<F>();
        int[][] idle = {
            new int[]{364,78,485,216}, new int[]{485,78,590,216}, new int[]{590,78,696,216},
            new int[]{696,78,812,216}, new int[]{812,78,920,216} };
        for (int i = 0; i < idle.Length; i++) l.Add(new F("gf_idle_" + i, idle[i], 'c'));

        int[] fly = { 4, 5, 6, 7 };
        for (int i = 0; i < fly.Length; i++) l.Add(new F("gf_fly_" + i, fly[i], 'c'));
        int[] land = { 11, 12, 13, 16 };
        for (int i = 0; i < land.Length; i++) l.Add(new F("gf_land_" + i, land[i], 'c'));
        int[] claw = { 21, 14, 22, 15 };
        for (int i = 0; i < claw.Length; i++) l.Add(new F("gf_claw_" + i, claw[i], 'c'));
        int[] pounce = { 25, 26, 28, 29, 34, 35 };
        for (int i = 0; i < pounce.Length; i++) l.Add(new F("gf_pounce_" + i, pounce[i], 'c'));

        l.Add(new F("gf_gust_0", 30, 'c'));
        l.Add(new F("gf_gust_1", new int[] { 1080, 504, 1262, 644 }, 'c'));
        l.Add(new F("gf_gust_2", new int[] { 1262, 504, 1356, 644 }, 'c'));
        l.Add(new F("gf_gust_3", new int[] { 1356, 504, 1522, 644 }, 'c'));

        int[] hurt = { 38, 39, 41, 42 };
        for (int i = 0; i < hurt.Length; i++) l.Add(new F("gf_hurt_" + i, hurt[i], 'c'));
        int[] death = { 43, 44, 45, 47 };
        for (int i = 0; i < death.Length; i++) l.Add(new F("gf_death_" + i, death[i], 'c'));

        l.Add(new F("gf_fx_slash", 64, 'm'));
        l.Add(new F("gf_fx_impact", 60, 'm'));
        l.Add(new F("gf_fx_gust", 62, 'm'));
        l.Add(new F("gf_fx_feather", 58, 'm'));
        return l;
    }

    public static string SliceSheet()
    {
        string path = SkyEnemyTools.Dir + Sheet + "_clean.png";
        int W, H;
        Color32[] px = SkyEnemyTools.ReadPixels(path, out W, out H);
        List<int[]> comps = SkyEnemyTools.Components(Sheet, 1, 40);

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

        foreach (F f in Frames())
        {
            int x0, y0, x1, y1;
            if (f.id >= 0) { int[] c = comps[f.id]; x0 = c[0]; y0 = c[1]; x1 = c[0] + c[2]; y1 = c[1] + c[3]; }
            else { x0 = f.rect[0]; y0 = f.rect[1]; x1 = f.rect[2]; y1 = f.rect[3]; }

            int bx0 = W, by0 = H, bx1 = 0, by1 = 0;
            double sx = 0, sy = 0, sw = 0;
            for (int y = y0; y < y1 && y < H; y++)
                for (int x = x0; x < x1 && x < W; x++)
                {
                    int a = px[(H - 1 - y) * W + x].a;
                    if (a == 0) continue;
                    if (x < bx0) bx0 = x; if (x > bx1) bx1 = x; if (y < by0) by0 = y; if (y > by1) by1 = y;
                    sx += x * (double)a; sy += y * (double)a; sw += a;
                }
            if (sw <= 0) { sb.AppendLine("EMPTY " + f.name); continue; }

            int w = bx1 - bx0 + 1, h = by1 - by0 + 1;
            float p0, p1;
            if (f.piv == 'c') { p0 = (float)((sx / sw - bx0 + 0.5) / w); p1 = (float)(1.0 - (sy / sw - by0 + 0.5) / h); }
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

    private class Clip
    {
        public string name; public string[] frames; public float fps; public bool loop; public float[] scales;
        public Clip(string n, string prefix, int[] idx, float fps, bool loop, float scale)
        {
            name = n; this.fps = fps; this.loop = loop;
            frames = new string[idx.Length]; scales = new float[idx.Length];
            for (int i = 0; i < idx.Length; i++) { frames[i] = prefix + idx[i]; scales[i] = scale; }
        }
    }

    private static int[] R(int n) { int[] a = new int[n]; for (int i = 0; i < n; i++) a[i] = i; return a; }

    public static string BuildClips()
    {
        float b = Base;
        List<Clip> l = new List<Clip>();
        l.Add(new Clip("gf_Idle", "gf_idle_", R(5), 8f, true, b));
        l.Add(new Clip("gf_Fly", "gf_fly_", R(4), 10f, true, b));
        l.Add(new Clip("gf_Land", "gf_land_", R(4), 10f, false, b));
        l.Add(new Clip("gf_Claw", "gf_claw_", R(4), 12f, false, b));
        l.Add(new Clip("gf_Pounce", "gf_pounce_", R(6), 10f, false, b));
        l.Add(new Clip("gf_Gust", "gf_gust_", new int[] { 0, 0, 1, 3, 3 }, 9f, false, b));
        l.Add(new Clip("gf_Hurt", "gf_hurt_", R(4), 14f, false, b));
        l.Add(new Clip("gf_Death", "gf_death_", R(4), 8f, false, b));
        ApplyScaleTable(l);
        return Build(l);
    }

    // hook for per-frame size corrections (filled in after measuring)
    public static float[][] ScaleTable;
    private static void ApplyScaleTable(List<Clip> l) { }

    private static Dictionary<string, Sprite> Load()
    {
        Dictionary<string, Sprite> d = new Dictionary<string, Sprite>();
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(SkyEnemyTools.Dir + Sheet + "_clean.png"))
        { Sprite s = o as Sprite; if (s != null) d[s.name] = s; }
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

    private static string Build(List<Clip> clips)
    {
        StringBuilder sb = new StringBuilder();
        Dictionary<string, Sprite> sprites = Load();
        EnsureFolder(Root + "Animations");
        string ctrlPath = Root + "Animations/" + Sheet + ".controller";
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

            AnimationClipSettings st = AnimationUtility.GetAnimationClipSettings(clip);
            st.loopTime = c.loop;
            AnimationUtility.SetAnimationClipSettings(clip, st);

            string clipPath = Root + "Animations/" + c.name + ".anim";
            AssetDatabase.DeleteAsset(clipPath);
            AssetDatabase.CreateAsset(clip, clipPath);
            ctrl.AddMotion(clip);
            sb.AppendLine("clip " + c.name + " " + c.frames.Length);
        }
        EditorUtility.SetDirty(ctrl);
        AssetDatabase.SaveAssets();
        return sb.ToString();
    }

    private static Sprite One(Dictionary<string, Sprite> d, string n) { Sprite s; d.TryGetValue(n, out s); return s; }

    public static string BuildPrefab()
    {
        Dictionary<string, Sprite> sp = Load();
        string path = Root + "Prefabs/" + Sheet + ".prefab";
        EnsureFolder(Root + "Prefabs");

        GameObject root = new GameObject(Sheet);
        root.tag = "Enemy";
        root.layer = LayerMask.NameToLayer("Enemy");

        Rigidbody2D rb = root.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 0f; rb.mass = 5f; rb.linearDamping = 0f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        CapsuleCollider2D col = root.AddComponent<CapsuleCollider2D>();
        col.size = new Vector2(2.4f, 3.2f);
        col.direction = CapsuleDirection2D.Vertical;
        col.sharedMaterial = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>("Assets/Assets2/Ignivar/Prefab/IgnivarBody.physicsMaterial2D");

        GameObject gfx = new GameObject("Graphics");
        gfx.transform.SetParent(root.transform, false);
        gfx.transform.localScale = new Vector3(Base, Base, 1f);
        SpriteRenderer sr = gfx.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 5;
        sr.sprite = One(sp, "gf_idle_0");
        Animator an = gfx.AddComponent<Animator>();
        an.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Root + "Animations/" + Sheet + ".controller");

        SkyEnemyAI ai = root.AddComponent<SkyEnemyAI>();
        ai.kind = SkyEnemyAI.Kind.Griffin;
        ai.animator = an;
        ai.sprite = sr;
        ai.maxHealth = 70f;
        ai.detectionRange = 18f;
        ai.moveSpeed = 4f;
        ai.preferredDistance = 5.5f;
        ai.hoverHeight = 2.4f;
        ai.attackCooldown = 2.2f;
        ai.slashFrames = new Sprite[] { One(sp, "gf_fx_slash") };
        ai.pulseFrames = new Sprite[] { One(sp, "gf_fx_impact") };
        ai.gustFrames = new Sprite[] { One(sp, "gf_fx_gust") };
        ai.featherSprite = One(sp, "gf_fx_feather");

        root.AddComponent<EnemyHealthBar>();
        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return "prefab saved=" + (saved != null);
    }
}
