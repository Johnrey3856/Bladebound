using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// =============================================================
// LEVEL 10 BUILDER  -  GIANT MUSHROOM FOREST
//
// Rebuilds the platforms and the traps of the open "Level 10" scene
// with the Giant Mushroom Platforms sheet and the Giant Mushroom
// background. NO monsters: only platforms, traps, potions and the exit.
//
//   Tools > Level 10 > Build Giant Mushroom Level
//
// Jumps are placed from the measured walkable edge of every platform
// plus an exact gap (single jump: about 4.7 across / 2.4 up).
// =============================================================

public static class Level10MushroomBuilder
{
    private const string SheetPath = "Assets/Bladebound/Platform/Giant Mushroom Platforms.png";
    private const string BackgroundPath = "Assets/Bladebound/Backgrounds/Giant Mushroom background.png";
    private const string PotionPath = "Assets/Bladebound/Prefabs/HealthPotion.prefab";

    // extra cut-outs
    private const int MaceChain = 1000, MaceBar = 1001, SawBlade = 1002, Boulder = 1003;

    private const int OrderSky = -20;
    private const int OrderBackDecor = 0;
    private const int OrderPlatform = 1;
    private const int OrderSolid = 2;

    private const float PlatformThickness = 0.9f;

    private static Dictionary<int, Sprite> sprites;
    private static Dictionary<int, Surface> surfaces;
    private static Color32[] pixels;
    private static int sheetWidth;

    private struct Surface { public int w, h, row, left, right; }

    private class Plat
    {
        public float left, right, y;
        public float Center { get { return (left + right) * 0.5f; } }
        public float Width { get { return right - left; } }
    }

    private static Transform gPlatforms, gHazards, gDecor, gPotions, gSky, gWalls, gEnemies;
    private static Plat prev;
    private static int platformCount;
    private static float minX, maxX, minY, maxY;
    private static StringBuilder log;
    private static List<Rect> reserved;
    private static List<Plat> bigPlatforms;

    [MenuItem("Tools/Level 10/Build Giant Mushroom Level")]
    public static void BuildMenu() { Debug.Log(Build()); }

    // =========================================================
    // THE LEVEL
    // =========================================================

    public static string Build()
    {
        Scene scene = SceneManager.GetActiveScene();

        if (scene.name != "Level 10")
            return "Open the Level 10 scene first (the open scene is '" + scene.name + "').";

        LoadAssets();

        log = new StringBuilder();
        reserved = new List<Rect>();
        bigPlatforms = new List<Plat>();
        platformCount = 0;
        minX = minY = float.MaxValue;
        maxX = maxY = float.MinValue;

        RemoveOldContent(scene);

        gSky = Group("Background");
        gDecor = Group("Decorations");
        gPlatforms = Group("Platform");
        gHazards = Group("Hazards");
        gPotions = Group("Bottle");
        gEnemies = Group("Enemies");     // left empty on purpose: no monsters in this level
        gWalls = Group("Walls");

        // ===== 1. MUSHROOM MEADOW ==================================
        Plat start = Place(1, 0f, 0f, 3.4f, false, "Start Platform", false);
        prev = start;
        Decor(41, start.left + 1.0f, start.y, 2.4f, false, 0.05f);
        Decor(14, start.right - 0.8f, start.y, 2.6f);

        Plat m1 = Chain(0, 3.4f, 0.6f, 3.4f, false, "Meadow Step 1");
        Plat m2 = Chain(4, 3.4f, 0.6f, 3.4f, false, "Meadow Step 2");
        Potion(m2.Center - 1.0f, m2.y);
        Plat m3 = Chain(10, 3.5f, 0.0f, 3.4f, false, "Meadow Walk");
        Spikes(24, m3.Center + 0.4f, m3.y, 1.9f, 8f);
        Plat m4 = Chain(12, 3.6f, 0.8f, 3.4f, false, "Spore Hop 1");
        Plat m5 = Chain(13, 3.6f, 0.8f, 3.4f, false, "Spore Hop 2 (crumbling)", true);

        // ===== 2. MACE HALL ========================================
        Plat h1 = Chain(11, 3.4f, 0.6f, 3.4f, false, "Mace Hall 1");
        Spikes(25, h1.Center, h1.y, 1.7f, 8f);
        Plat h2 = Chain(6, 3.6f, 0.4f, 3.4f, false, "Mace Hall 2");
        Mace(h2.Center, h2.y, 2.3f, 0.0f, 3.0f, 52f, 12f);
        Plat h3 = Chain(9, 3.4f, 0.4f, 3.4f, false, "Mace Hall 3");
        Spikes(27, h3.left + 1.2f, h3.y, 1.5f, 8f);
        Potion(h3.right - 1.0f, h3.y);
        Plat h4 = Chain(1, 3.4f, 0.4f, 3.4f, false, "Mace Hall 4");
        Mace(h4.left + 2.0f, h4.y, 2.3f, 0.5f, 2.8f, 52f, 12f);
        Mace(h4.right - 2.0f, h4.y, 2.3f, 0.0f, 2.8f, 52f, 12f);
        Decor(41, h4.Center, h4.y, 2.4f, false, 0.05f);

        // ===== 3. VINE ASCENT ======================================
        Plat v1 = Chain(7, 3.2f, 1.6f, 3.4f, false, "Vine Pillar 1");
        Plat v2 = Chain(2, 3.2f, 1.8f, 3.4f, false, "Vine Pillar 2");
        Plat v3 = Chain(7, 3.2f, 1.8f, 3.4f, true, "Vine Pillar 3");
        Plat v4 = Chain(8, 3.4f, 1.0f, 3.4f, false, "Vine Plateau");
        Spikes(25, v4.left + 1.8f, v4.y, 1.6f, 8f);
        Potion(v4.Center + 0.8f, v4.y);
        Spring(v4.right - 0.9f, v4.y, 2.6f);

        // the spring throws you onto a high ledge
        Plat s1 = Chain(16, 5.4f, 5.0f, 3.4f, false, "High Ledge");
        Spikes(24, s1.Center, s1.y, 1.8f, 8f);

        // ===== 4. SAW GARDEN =======================================
        Plat g1 = Chain(10, 3.4f, -1.2f, 3.4f, false, "Saw Garden 1");
        Saw(g1.Center, g1.y + 2.3f, 1.9f, new Vector2(0f, 1.6f), 2.0f, 12f);
        Plat g2 = Chain(11, 3.6f, -0.8f, 3.4f, false, "Saw Garden 2");
        Saw(g2.Center, g2.y + 1.6f, 1.9f, new Vector2(3.2f, 0f), 2.6f, 12f);
        Spikes(27, g2.right - 1.4f, g2.y, 1.5f, 8f);
        Plat g3 = Chain(4, 3.6f, -0.8f, 3.4f, false, "Saw Garden 3");
        Plat g4 = Chain(12, 3.6f, -0.8f, 3.4f, false, "Falling Spore 1 (crumbling)", true);
        Plat g5 = Chain(13, 3.6f, -0.8f, 3.4f, false, "Falling Spore 2 (crumbling)", true);
        Plat g6 = Chain(0, 3.6f, -0.8f, 3.4f, false, "Garden Rest");
        Potion(g6.Center, g6.y);

        // ===== 5. LAVA CHASM =======================================
        Plat l1 = Chain(1, 3.4f, -0.8f, 3.4f, false, "Chasm Edge");
        Decor(41, l1.left + 0.8f, l1.y, 2.4f, false, 0.05f);
        Plat ferryStart = Place(11, l1.right + 3.0f + 2.5f, l1.y, 3.4f, false, "Mushroom Ferry", false);
        AddMoving(ferryStart, new Vector2(14.0f, 0f), 3.0f, 0.7f, 0f);
        Lava((l1.right + ferryStart.right + 14.0f) * 0.5f - 1.0f, l1.y - 4.4f, 26f);
        Saw(ferryStart.Center + 7.0f, l1.y + 4.6f, 1.9f, new Vector2(0f, 1.8f), 2.0f, 12f);
        prev = new Plat { left = ferryStart.left + 14.0f, right = ferryStart.right + 14.0f, y = l1.y };

        Plat l2 = Chain(10, 3.2f, -0.6f, 3.4f, false, "Chasm Landing");
        RollingBoulder(l2.left + 1.8f, l2.y, 2.2f, l2.Width - 3.6f, 2.6f);
        Plat l3 = Chain(8, 3.4f, -0.4f, 3.4f, false, "Cinder Step");
        Plat l4 = Chain(16, 3.5f, 0.0f, 3.4f, false, "Ember Isle 1");
        Flame(l4.Center, l4.y, 2.6f, 0.0f);
        Plat l5 = Chain(0, 3.5f, 0.4f, 3.4f, false, "Ember Isle 2");
        Flame(l5.Center, l5.y, 2.6f, 0.5f);
        Lava((l3.Center + l5.Center) * 0.5f, l3.y - 4.0f, 22f);
        Plat l6 = Chain(4, 3.5f, 0.4f, 3.4f, false, "Ember Isle 3");
        Potion(l6.left + 1.4f, l6.y);

        // ===== 6. SPIKE CLIMB ======================================
        Plat c1 = Chain(11, 3.4f, 0.8f, 3.4f, false, "Spike Climb 1");
        FallingBoulder(c1.Center, c1.y, 9.0f);
        Plat c2 = Chain(7, 3.2f, 1.4f, 3.4f, false, "Spike Pillar 1");
        Plat c3 = Chain(2, 3.2f, 1.4f, 3.4f, true, "Spike Pillar 2");
        Plat c4 = Chain(10, 3.4f, 0.8f, 3.4f, false, "Spike Climb 2");
        Spikes(48, c4.Center, c4.y, 1.5f, 8f);
        Plat c5 = Chain(6, 3.5f, 0.4f, 3.4f, false, "Spike Climb 3");
        FallingBoulder(c5.Center + 0.5f, c5.y, 9.0f);
        Mace(c5.left + 1.8f, c5.y, 2.3f, 0.25f, 3.0f, 52f, 12f);
        Plat c6 = Chain(9, 3.4f, 0.4f, 3.4f, false, "Spike Climb 4");
        Spikes(25, c6.Center, c6.y, 1.7f, 8f);

        // ===== 7. GIANT MUSHROOM SUMMIT ============================
        Plat t1 = Chain(1, 3.4f, 0.2f, 3.4f, false, "Summit Landing");
        Potion(t1.Center, t1.y);
        Decor(41, t1.left + 0.8f, t1.y, 2.4f, false, 0.05f);
        Plat t2 = Chain(10, 3.4f, 0.2f, 3.4f, false, "Summit 1");
        Flame(t2.Center - 1.2f, t2.y, 2.6f, 0.0f);
        Flame(t2.Center + 1.6f, t2.y, 2.6f, 0.5f);
        Plat t3 = Chain(11, 3.5f, 0.2f, 3.4f, false, "Summit 2");
        RollingBoulder(t3.left + 1.6f, t3.y, 2.2f, t3.Width - 3.2f, 3.0f);
        Plat t4 = Chain(6, 3.5f, 0.2f, 3.4f, false, "Summit 3");
        Mace(t4.Center, t4.y, 2.3f, 0.0f, 2.8f, 55f, 14f);
        Plat t5 = Chain(1, 3.5f, 0.2f, 3.4f, false, "Summit 4");
        Spikes(25, t5.Center - 0.6f, t5.y, 1.7f, 8f);
        Crate(68, t5.right - 1.2f, t5.y, 2.0f);

        // the final stretch: three joined islands to the exit
        Plat e1 = Chain(1, 3.4f, 0.3f, 3.4f, false, "Exit Walk 1");
        Potion(e1.left + 1.4f, e1.y);
        Plat e2 = Chain(10, -0.2f, 0.0f, 3.4f, true, "Exit Walk 2");
        Plat e3 = Chain(11, -0.2f, 0.0f, 3.4f, false, "Exit Walk 3");

        float gateX = e3.right - 3.2f;
        Gate(gateX, e3.y);
        Decor(41, e1.left + 3.0f, e1.y, 2.4f, false, 0.05f);
        Decor(41, e2.Center, e2.y, 2.4f, false, 0.05f);

        // ---------------------------------------------------------
        DecorateBigPlatforms();
        BuildSky();
        BuildWallsAndBounds(start, gateX);
        PlacePlayerAndCamera(start);

        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene);

        log.AppendLine("platforms: " + platformCount + " | spans x " + minX.ToString("0") + " .. " + maxX.ToString("0") + ", y " + minY.ToString("0") + " .. " + maxY.ToString("0") + " | gate x " + gateX.ToString("0.0"));
        log.AppendLine(saved ? "scene saved" : "SAVE FAILED");
        return log.ToString();
    }

    // =========================================================
    // ASSETS + MEASURING
    // =========================================================

    private static void LoadAssets()
    {
        sprites = new Dictionary<int, Sprite>();

        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(SheetPath))
        {
            Sprite s = o as Sprite;
            if (s == null) continue;

            if (s.name.StartsWith("Mush_") && char.IsDigit(s.name[5])) sprites[int.Parse(s.name.Substring(5))] = s;
            else if (s.name == "Mush_mace") sprites[MaceChain] = s;
            else if (s.name == "Mush_bar") sprites[MaceBar] = s;
            else if (s.name == "Mush_saw") sprites[SawBlade] = s;
            else if (s.name == "Mush_boulder") sprites[Boulder] = s;
        }

        byte[] bytes = System.IO.File.ReadAllBytes(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", SheetPath)));
        Texture2D t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        ImageConversion.LoadImage(t, bytes);
        pixels = t.GetPixels32();
        sheetWidth = t.width;
        Object.DestroyImmediate(t);

        surfaces = new Dictionary<int, Surface>();
    }

    // the grass you actually stand on (see Level10Builder): ignores mushrooms, vines and spikes
    private static Surface Measure(int idx)
    {
        Surface cached;
        if (surfaces.TryGetValue(idx, out cached)) return cached;

        Sprite sp = sprites[idx];
        int x0 = (int)sp.rect.x, y0 = (int)sp.rect.y, w = (int)sp.rect.width, h = (int)sp.rect.height;

        int[] top = new int[w];
        for (int x = 0; x < w; x++)
        {
            top[x] = -1;
            for (int y = h - 1; y >= 0; y--)
            {
                if (pixels[(y0 + y) * sheetWidth + x0 + x].a > 90) { top[x] = y; break; }
            }
        }

        int bodyRow = h - 1, bodyL = 0, bodyR = w - 1;

        for (int y = h - 1; y >= 0; y--)
        {
            int best = 0, bestL = 0, bestR = 0, start = -1;

            for (int x = 0; x <= w; x++)
            {
                bool on = x < w && pixels[(y0 + y) * sheetWidth + x0 + x].a > 90;
                if (on && start < 0) start = x;
                if (!on && start >= 0)
                {
                    if (x - start > best) { best = x - start; bestL = start; bestR = x - 1; }
                    start = -1;
                }
            }

            if (best >= w * 0.55f) { bodyRow = y; bodyL = bestL; bodyR = bestR; break; }
        }

        int span = bodyR - bodyL + 1;
        int bins = h / 6 + 2;
        int[] histogram = new int[bins];

        for (int x = bodyL; x <= bodyR; x++)
            if (top[x] >= 0) histogram[top[x] / 6]++;

        int level = bodyRow;
        int bestCount = 0, bestBin = -1;

        for (int b = bins - 1; b >= 1; b--)
        {
            int count = histogram[b] + histogram[b - 1];
            if (count > bestCount) { bestCount = count; bestBin = b; }
        }

        if (bestBin >= 1 && bestCount >= span * 0.25f)
        {
            List<int> inBin = new List<int>();
            for (int x = bodyL; x <= bodyR; x++)
                if (top[x] >= (bestBin - 1) * 6 && top[x] <= bestBin * 6 + 5) inBin.Add(top[x]);
            inBin.Sort();
            level = inBin[inBin.Count / 2];
        }

        int left = bodyL, right = bodyR;
        int bestLength = 0, runStart = -1;

        for (int x = bodyL; x <= bodyR + 1; x++)
        {
            bool ok = x <= bodyR && top[x] >= level - 8;
            if (ok && runStart < 0) runStart = x;
            if (!ok && runStart >= 0)
            {
                if (x - runStart > bestLength) { bestLength = x - runStart; left = runStart; right = x - 1; }
                runStart = -1;
            }
        }

        left = Mathf.Min(left + 3, right);
        right = Mathf.Max(right - 3, left);

        Surface s = new Surface();
        s.w = w; s.h = h; s.row = level; s.left = left; s.right = right;
        surfaces[idx] = s;
        return s;
    }

    // =========================================================
    // SCENE HELPERS
    // =========================================================

    private static void RemoveOldContent(Scene scene)
    {
        string[] names = { "Platform", "Hazards", "Decorations", "Background", "Walls", "Enemies", "BOSS", "Bottle",
                           "Ice Sky", "Ice Mid Layer", "Ice Decorations", "Ice Platforms", "Ice Obstacles",
                           "Ice Hazards", "Ice Potions", "Ice Enemies", "Ice Walls",
                           "SheetCam", "MushNumbers", "SheetGrid" };
        int removed = 0;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (System.Array.IndexOf(names, root.name) >= 0 || root.name.StartsWith("Bottle") || root.name.StartsWith("Show_"))
            {
                Object.DestroyImmediate(root);
                removed++;
            }
        }

        log.AppendLine("removed " + removed + " old objects");
    }

    private static Transform Group(string name) { return new GameObject(name).transform; }

    private static void Track(float x, float y)
    {
        minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x);
        minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y);
    }

    private static void SetNumber(Object target, string property, float value)
    {
        SerializedObject so = new SerializedObject(target);
        SerializedProperty p = so.FindProperty(property);

        if (p == null) { log.AppendLine("  (property '" + property + "' not found on " + target.GetType().Name + ")"); return; }

        if (p.propertyType == SerializedPropertyType.Integer) p.intValue = Mathf.RoundToInt(value);
        else if (p.propertyType == SerializedPropertyType.Boolean) p.boolValue = value > 0.5f;
        else p.floatValue = value;

        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Reserve(float centerX, float centerY, float width, float height)
    {
        reserved.Add(new Rect(centerX - width * 0.5f, centerY - height * 0.5f, width, height));
    }

    private static bool IsClear(Rect r)
    {
        foreach (Rect q in reserved) if (q.Overlaps(r)) return false;
        return true;
    }

    // =========================================================
    // PLATFORMS
    // =========================================================

    private static Plat Place(int idx, float surfaceCenterX, float surfaceY, float scale, bool flip, string name, bool crumble)
    {
        Surface s = Measure(idx);
        float u = scale / 100f;

        int L = flip ? s.w - 1 - s.right : s.left;
        int R = flip ? s.w - 1 - s.left : s.right;

        float surfaceCenterPx = (L + R) * 0.5f;
        float width = (R - L + 1) * u;

        float cx = surfaceCenterX - (surfaceCenterPx - s.w * 0.5f) * u;
        float cy = surfaceY - ((s.row + 1) - s.h * 0.5f) * u;

        GameObject go = new GameObject(name);
        go.transform.SetParent(gPlatforms, false);
        go.transform.position = new Vector3(cx, cy, 0f);
        go.transform.localScale = new Vector3(scale, scale, 1f);
        go.tag = "Ground";
        go.layer = LayerMask.NameToLayer("Ground");

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprites[idx];
        sr.flipX = flip;
        sr.sortingOrder = OrderPlatform;

        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        float thickness = PlatformThickness / scale;
        box.size = new Vector2((R - L + 1) / 100f, thickness);
        box.offset = new Vector2((surfaceCenterPx - s.w * 0.5f) / 100f, ((s.row + 1) - s.h * 0.5f) / 100f - thickness * 0.5f);

        if (crumble) go.AddComponent<CrumblingIcePlatform>();

        Plat p = new Plat();
        p.left = surfaceCenterX - width * 0.5f;
        p.right = surfaceCenterX + width * 0.5f;
        p.y = surfaceY;

        Track(p.left, surfaceY);
        Track(p.right, surfaceY);
        platformCount++;

        if (width >= 5.5f && !name.StartsWith("Mushroom Lift") && !name.StartsWith("Mushroom Ferry") && !name.StartsWith("Start"))
            bigPlatforms.Add(p);

        return p;
    }

    private static Plat Chain(int idx, float gap, float dy, float scale, bool flip, string name, bool crumble = false)
    {
        Surface s = Measure(idx);
        float u = scale / 100f;

        int L = flip ? s.w - 1 - s.right : s.left;
        int R = flip ? s.w - 1 - s.left : s.right;
        float width = (R - L + 1) * u;

        float centerX = prev.right + gap + width * 0.5f;
        float y = prev.y + dy;

        Plat p = Place(idx, centerX, y, scale, flip, name, crumble);
        prev = p;
        return p;
    }

    private static MovingIcePlatform AddMoving(Plat p, Vector2 travel, float speed, float pause, float delay)
    {
        GameObject go = gPlatforms.GetChild(gPlatforms.childCount - 1).gameObject;

        MovingIcePlatform m = go.AddComponent<MovingIcePlatform>();
        m.travel = travel;
        m.speed = speed;
        m.pauseAtEnds = pause;
        m.startDelay = delay;

        Track(p.left + travel.x, p.y + travel.y);
        Track(p.right + travel.x, p.y + travel.y);
        return m;
    }

    // =========================================================
    // TRAPS
    // =========================================================

    private static GameObject SpriteObject(Transform parent, string name, int idx, Vector2 center, float scale, int order, bool flip)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(center.x, center.y, 0f);
        go.transform.localScale = new Vector3(scale, scale, 1f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprites[idx];
        sr.sortingOrder = order;
        sr.flipX = flip;
        return go;
    }

    private static void AddTrap(GameObject go, float damage, float interval = 0.6f)
    {
        TrapDamage trap = go.AddComponent<TrapDamage>();
        SetNumber(trap, "damage", damage);
        SetNumber(trap, "damageInterval", interval);
    }

    // steel spikes growing out of a little grass base
    private static void Spikes(int idx, float centerX, float baseY, float scale, float damage)
    {
        Sprite sp = sprites[idx];
        float u = scale / 100f;
        float h = sp.rect.height, w = sp.rect.width;

        float centerY = baseY + (h * 0.5f - 3f) * u;
        GameObject go = SpriteObject(gHazards, "Spikes Mush_" + idx.ToString("00"), idx, new Vector2(centerX, centerY), scale, OrderSolid, false);

        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(w * 0.74f / 100f, h * 0.62f / 100f);
        box.offset = new Vector2(0f, -h * 0.04f / 100f);

        AddTrap(go, damage);
        Reserve(centerX, centerY, w * u, h * u);
        Track(centerX, baseY);
    }

    // a solid block you have to jump over
    private static void Crate(int idx, float centerX, float baseY, float scale)
    {
        Sprite sp = sprites[idx];
        float u = scale / 100f;
        float w = sp.rect.width, h = sp.rect.height;

        float centerY = baseY + (h * 0.5f - 2f) * u;
        GameObject go = SpriteObject(gHazards, "Crate " + idx, idx, new Vector2(centerX, centerY), scale, OrderSolid, false);
        go.tag = "Ground";
        go.layer = LayerMask.NameToLayer("Ground");

        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.size = new Vector2((w - 10f) / 100f, (h - 8f) / 100f);

        Reserve(centerX, centerY, w * u, h * u);
    }

    // a pendulum: a spiked mace on a chain that swings across the platform
    private static void Mace(float pivotX, float surfaceY, float scale, float phase, float period, float angle, float damage)
    {
        Sprite sp = sprites[MaceChain];
        float u = scale / 100f;
        float w = sp.rect.width, h = sp.rect.height;

        float pivotY = surfaceY + h * u + 0.7f;

        GameObject pivot = new GameObject("Swinging Mace");
        pivot.transform.SetParent(gHazards, false);
        pivot.transform.position = new Vector3(pivotX, pivotY, 0f);

        SwingingMace swing = pivot.AddComponent<SwingingMace>();
        swing.maxAngle = angle;
        swing.period = period;
        swing.phase = phase;

        GameObject body = SpriteObject(pivot.transform, "Mace", MaceChain, new Vector2(pivotX, pivotY - h * 0.5f * u), scale, OrderSolid, false);

        // the iron ball is the lowest part of the picture
        BoxCollider2D box = body.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(w * 0.8f / 100f, h * 0.36f / 100f);
        box.offset = new Vector2(0f, -h * 0.32f / 100f);

        AddTrap(body, damage);

        // the bar it hangs from
        SpriteObject(gDecor, "Mace Bar", MaceBar, new Vector2(pivotX, pivotY + 0.1f), scale, OrderBackDecor + 1, false);

        Reserve(pivotX, pivotY - h * 0.4f * u, 4.2f, h * u + 1f);
        Track(pivotX, pivotY + 1f);
    }

    // a spinning saw that patrols a little
    private static void Saw(float centerX, float centerY, float scale, Vector2 travel, float speed, float damage)
    {
        Sprite sp = sprites[SawBlade];

        GameObject go = new GameObject("Spinning Saw");
        go.transform.SetParent(gHazards, false);
        go.transform.position = new Vector3(centerX, centerY, 0f);

        CircleCollider2D circle = go.AddComponent<CircleCollider2D>();
        circle.isTrigger = true;
        circle.radius = Mathf.Min(sp.rect.width, sp.rect.height) * 0.42f / 100f * scale;

        AddTrap(go, damage);

        GameObject blade = SpriteObject(go.transform, "Blade", SawBlade, new Vector2(centerX, centerY), scale, OrderSolid, false);
        Spinner spin = blade.AddComponent<Spinner>();
        SetNumber(spin, "degreesPerSecond", 420f);

        if (travel != Vector2.zero)
        {
            MovingIcePlatform m = go.AddComponent<MovingIcePlatform>();
            m.travel = travel;
            m.speed = speed;
            m.pauseAtEnds = 0.25f;
        }

        Reserve(centerX + travel.x * 0.5f, centerY + travel.y * 0.5f, Mathf.Abs(travel.x) + 3f, Mathf.Abs(travel.y) + 3f);
        Track(centerX, centerY);
    }

    // a fire trap with a rhythm: off, warning, burning
    private static void Flame(float centerX, float baseY, float scale, float phase)
    {
        Sprite sp = sprites[43];
        float u = scale / 100f;
        float w = sp.rect.width, h = sp.rect.height;

        float centerY = baseY + (h * 0.5f - 2f) * u;
        GameObject go = SpriteObject(gHazards, "Flame Jet", 43, new Vector2(centerX, centerY), scale, OrderSolid, false);

        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(w * 0.9f / 100f, h * 0.8f / 100f);

        AddTrap(go, 12f, 0.5f);

        FlameJet jet = go.AddComponent<FlameJet>();
        jet.phase = phase;

        Reserve(centerX, centerY, w * u + 0.6f, h * u);
        Track(centerX, baseY);
    }

    // the mushroom spring: launches you upward
    private static void Spring(float centerX, float baseY, float scale)
    {
        Sprite sp = sprites[17];
        float u = scale / 100f;
        float w = sp.rect.width, h = sp.rect.height;

        float centerY = baseY + (h * 0.5f - 2f) * u;
        GameObject go = SpriteObject(gHazards, "Bounce Mushroom", 17, new Vector2(centerX, centerY), scale, OrderSolid, false);

        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(w * 0.8f / 100f, h * 0.6f / 100f);
        box.offset = new Vector2(0f, h * 0.05f / 100f);

        go.AddComponent<BouncePad>();

        Reserve(centerX, centerY, w * u + 1f, h * u);
    }

    // a pool of lava under a chasm
    private static void Lava(float centerX, float topY, float width)
    {
        Sprite sp = sprites[70];
        float sw = sp.rect.width / 100f, sh = sp.rect.height / 100f;
        float scaleX = width / sw;
        float scaleY = Mathf.Min(scaleX, 3.2f);

        GameObject go = new GameObject("Lava");
        go.transform.SetParent(gHazards, false);
        go.transform.position = new Vector3(centerX, topY - sh * scaleY * 0.5f, 0f);
        go.transform.localScale = new Vector3(scaleX, scaleY, 1f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sp;
        sr.sortingOrder = OrderSolid;

        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(sw * 0.96f, sh * 0.7f);
        box.offset = new Vector2(0f, -sh * 0.05f);

        AddTrap(go, 25f, 0.4f);
        Track(centerX - width * 0.5f, topY - 3f);
        Track(centerX + width * 0.5f, topY);
    }

    // a boulder that rolls back and forth across a platform
    private static void RollingBoulder(float startX, float baseY, float scale, float distance, float speed)
    {
        Sprite sp = sprites[Boulder];
        float u = scale / 100f;
        float w = sp.rect.width, h = sp.rect.height;

        float centerY = baseY + h * 0.5f * u;
        GameObject go = new GameObject("Rolling Boulder");
        go.transform.SetParent(gHazards, false);
        go.transform.position = new Vector3(startX, centerY, 0f);

        CircleCollider2D circle = go.AddComponent<CircleCollider2D>();
        circle.isTrigger = true;
        circle.radius = Mathf.Min(w, h) * 0.44f / 100f * scale;

        AddTrap(go, 10f);

        GameObject pic = SpriteObject(go.transform, "Picture", Boulder, new Vector2(startX, centerY), scale, OrderSolid, false);
        Spinner spin = pic.AddComponent<Spinner>();
        SetNumber(spin, "degreesPerSecond", -240f);

        MovingIcePlatform m = go.AddComponent<MovingIcePlatform>();
        m.travel = new Vector2(distance, 0f);
        m.speed = speed;
        m.pauseAtEnds = 0.4f;

        Reserve(startX + distance * 0.5f, centerY, distance + w * u, h * u);
        Track(startX + distance, baseY);
    }

    // a boulder hanging under a floating vine island; it drops when you walk beneath it
    private static void FallingBoulder(float centerX, float groundY, float hangHeight)
    {
        float hangTop = groundY + hangHeight;

        float anchorScale = 1.7f;
        float anchorHeight = sprites[9].rect.height / 100f * anchorScale;
        SpriteObject(gDecor, "Boulder Anchor", 9, new Vector2(centerX, hangTop + anchorHeight * 0.38f), anchorScale, OrderBackDecor, false);

        float scale = 2.2f;
        float stoneHeight = sprites[Boulder].rect.height / 100f * scale;
        GameObject go = SpriteObject(gHazards, "Falling Boulder", Boulder, new Vector2(centerX, hangTop - stoneHeight * 0.5f + 0.1f), scale, OrderSolid, false);

        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(sprites[Boulder].rect.width * 0.8f / 100f, sprites[Boulder].rect.height * 0.85f / 100f);

        FallingIcicle fall = go.AddComponent<FallingIcicle>();
        fall.damage = 18f;

        Track(centerX, hangTop + anchorHeight);
    }

    // =========================================================
    // DECORATION
    // =========================================================

    private static void Decor(int idx, float centerX, float baseY, float scale, bool flip = false, float pulse = 0f)
    {
        Sprite sp = sprites[idx];
        float u = scale / 100f;
        float w = sp.rect.width * u, h = sp.rect.height * u;

        float[] shifts = { 0f, 1.6f, -1.6f, 3.2f, -3.2f };

        foreach (float shift in shifts)
        {
            float cx = centerX + shift;
            Rect area = new Rect(cx - w * 0.4f, baseY, w * 0.8f, h * 0.95f);

            if (!IsClear(area)) continue;

            GameObject go = SpriteObject(gDecor, "Decor Mush_" + idx.ToString("00"), idx, new Vector2(cx, baseY + (sp.rect.height * 0.5f - 3f) * u), scale, OrderBackDecor, flip);

            if (pulse > 0f)
            {
                FloatBob bob = go.AddComponent<FloatBob>();
                bob.amplitude = 0f;
                bob.pulse = pulse;
                bob.speed = 3.2f;
            }

            return;
        }

        log.AppendLine("  (decoration Mush_" + idx.ToString("00") + " near x=" + centerX.ToString("0") + " left out: no clear space)");
    }

    // torches and ladders standing behind the wide platforms
    private static void DecorateBigPlatforms()
    {
        System.Random rnd = new System.Random(31);

        for (int i = 0; i < bigPlatforms.Count; i++)
        {
            Plat p = bigPlatforms[i];

            if (i % 2 == 0) Decor(42 + rnd.Next(2), p.left + p.Width * 0.12f, p.y, 2.4f, false, 0.05f);
            if (i % 3 == 1) Decor(rnd.Next(2) == 0 ? 14 : 15, p.right - p.Width * 0.15f, p.y, 2.4f, false);
        }
    }

    // =========================================================
    // POTIONS AND THE EXIT
    // =========================================================

    private static void Potion(float x, float surfaceY)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PotionPath);

        if (prefab == null) { log.AppendLine("MISSING PREFAB " + PotionPath); return; }

        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, gPotions);
        go.name = "Health Potion";
        go.transform.position = new Vector3(x, surfaceY + 1.1f, 0f);

        FloatBob bob = go.AddComponent<FloatBob>();
        bob.amplitude = 0.14f;
        bob.speed = 2.0f;

        Reserve(x, surfaceY + 1.1f, 1.6f, 2.0f);
    }

    // two vine pillars with a glowing doorway between them; walking in goes on to Level 11
    private static void Gate(float x, float surfaceY)
    {
        Scene scene = SceneManager.GetActiveScene();
        GameObject exit = null;

        foreach (GameObject root in scene.GetRootGameObjects())
            if (root.name == "Checkpoint") exit = root;

        if (exit == null) { log.AppendLine("no 'Checkpoint' (exit) object found"); return; }

        for (int i = exit.transform.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(exit.transform.GetChild(i).gameObject);

        float centerY = surfaceY + 1.9f;
        exit.transform.position = new Vector3(x, centerY, 0f);
        exit.transform.localScale = Vector3.one;

        SpriteRenderer sr = exit.GetComponent<SpriteRenderer>();
        if (sr != null) { sr.sprite = null; sr.sortingOrder = OrderSolid; }

        BoxCollider2D box = exit.GetComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(1.6f, 3.6f);
        box.offset = Vector2.zero;

        FinishPoint fp = exit.GetComponent<FinishPoint>();
        SetNumber(fp, "goNextLevel", 1f);

        SerializedObject so = new SerializedObject(fp);
        so.FindProperty("levelName").stringValue = "Level 11";
        so.ApplyModifiedPropertiesWithoutUndo();

        // the doorway: a glowing teal oval between two pillars
        GameObject glow = new GameObject("Portal Glow");
        glow.transform.SetParent(exit.transform, false);
        glow.transform.localPosition = Vector3.zero;
        glow.transform.localScale = new Vector3(2.6f, 4.6f, 1f);

        SpriteRenderer gsr = glow.AddComponent<SpriteRenderer>();
        gsr.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        gsr.color = new Color(1f, 0.9f, 0.4f, 0.85f);
        gsr.sortingOrder = OrderPlatform;

        FloatBob pulse = glow.AddComponent<FloatBob>();
        pulse.amplitude = 0f;
        pulse.pulse = 0.07f;
        pulse.speed = 2.2f;

        float pillarScale = 2.0f;
        SpriteObject(gDecor, "Gate Pillar L", 7, new Vector2(x - 1.7f, surfaceY + (sprites[7].rect.height * 0.5f - 3f) / 100f * pillarScale), pillarScale, OrderSolid, false);
        SpriteObject(gDecor, "Gate Pillar R", 7, new Vector2(x + 1.7f, surfaceY + (sprites[7].rect.height * 0.5f - 3f) / 100f * pillarScale), pillarScale, OrderSolid, true);

        Reserve(x, centerY, 6.0f, 6.5f);
        Decor(42, x - 4.2f, surfaceY, 2.6f, false, 0.05f);
        Decor(42, x + 4.2f, surfaceY, 2.6f, true, 0.05f);

        Track(x, surfaceY);
    }

    // =========================================================
    // BACKGROUND
    // =========================================================

    private static void BuildSky()
    {
        Sprite sky = null;

        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(BackgroundPath))
        {
            Sprite s = o as Sprite;
            if (s != null) sky = s;
        }

        if (sky == null) { log.AppendLine("background sprite not found"); return; }

        // covers y = -15 .. 36, so the camera never sees past it
        float scale = 5.0f;
        float tileWidth = sky.rect.width / 100f * scale;
        float centerX = (minX + maxX) * 0.5f;
        float centerY = 10f;
        int tiles = Mathf.CeilToInt((maxX - minX) / tileWidth / 2f) + 2;

        // mirrored neighbours, so the giant mushrooms at the edges meet each other
        for (int k = -tiles; k <= tiles; k++)
        {
            GameObject tile = new GameObject("Background " + (k + tiles + 1));
            tile.transform.SetParent(gSky, false);
            tile.transform.position = new Vector3(centerX + k * tileWidth, centerY, 5f);
            tile.transform.localScale = new Vector3(scale, scale, 1f);

            SpriteRenderer sr = tile.AddComponent<SpriteRenderer>();
            sr.sprite = sky;
            sr.sortingOrder = OrderSky;
            sr.flipX = (Mathf.Abs(k) % 2 != 0);
        }
    }

    // =========================================================
    // WALLS, CAMERA LIMITS, PLAYER
    // =========================================================

    private static void BuildWallsAndBounds(Plat start, float gateX)
    {
        float leftX = start.left - 12f;
        float rightX = gateX + 9f;

        foreach (float x in new float[] { leftX, rightX })
        {
            GameObject wall = new GameObject(x == leftX ? "LeftWall" : "RightWall");
            wall.transform.SetParent(gWalls, false);
            wall.transform.position = new Vector3(x, (minY + maxY) * 0.5f, 0f);

            BoxCollider2D box = wall.AddComponent<BoxCollider2D>();
            box.size = new Vector2(1f, 90f);
        }

        Scene scene = SceneManager.GetActiveScene();

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name != "BOUNDMAN") continue;

            float x0 = leftX - 2f, x1 = rightX + 2f;
            float y0 = -9f, y1 = 29f;

            root.transform.position = new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, 0f);
            root.transform.localScale = Vector3.one;

            BoxCollider2D box = root.GetComponent<BoxCollider2D>();
            box.offset = Vector2.zero;
            box.size = new Vector2(x1 - x0, y1 - y0);
        }
    }

    private static void PlacePlayerAndCamera(Plat start)
    {
        Scene scene = SceneManager.GetActiveScene();
        Vector3 spawn = new Vector3(start.Center - 1.5f, start.y + 1.15f, 0f);

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == "Warrior_1")
            {
                root.transform.position = spawn;
                Rigidbody2D rb = root.GetComponent<Rigidbody2D>();
                if (rb != null) rb.linearVelocity = Vector2.zero;
            }
            else if (root.name == "CinemachineCamera" || root.name == "Main Camera")
                root.transform.position = new Vector3(spawn.x, spawn.y, root.transform.position.z);
            else if (root.name == "Respawn Point" || root.name == "SpawnPoint")
                root.transform.position = new Vector3(spawn.x, spawn.y, 0f);
        }
    }
}
