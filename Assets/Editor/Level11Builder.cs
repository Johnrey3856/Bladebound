using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// =============================================================
// LEVEL 11 BUILDER  -  THE ANCIENT TEMPLE
//
// Builds the whole level into the open "Level 11" scene:
//   Tools > Level 11 > Build Ancient Temple
//
// Built the way the other levels are: groups called Platform /
// Hazards / Decorations / Background / Walls / Enemies / Bottle,
// platforms are a sprite + a BoxCollider2D on the Ground layer
// fitted to the stone you can SEE, enemies are drawn above the
// platforms, the player above both, and a static mirrored background.
//
// Every platform is placed by its measured walkable edge plus an
// exact gap, so the jumps are exactly as designed:
//   single jump : clears about 4.7 units across, climbs about 2.4
//   double jump : clears about 8 units across, climbs about 4.8
// Safe to run again: it removes what it built last time first.
// =============================================================

public static class Level11Builder
{
    private const string SheetPath = "Assets/Bladebound/Platform/Ancient temple obstacle.png";
    private const string BackgroundPath = "Assets/Bladebound/Backgrounds/Ancient temple background.png";
    private const string PotionPath = "Assets/Bladebound/Prefabs/HealthPotion.prefab";
    private const string MusicPath = "Assets/Bladebound/Audio/music/szegvaria-cave-temple-atmo-orchestral-drone-thriller-9357.mp3";

    // draw order (higher = on top). The player is 3, the enemies copy 2.
    private const int OrderSky = -20;
    private const int OrderBackDecor = 0;
    private const int OrderPlatform = 1;
    private const int OrderSolid = 2;

    private const float PlatformThickness = 0.9f;

    private static Dictionary<int, Sprite> sprites;
    private static Dictionary<int, Surface> surfaces;
    private static Color32[] pixels;
    private static int sheetWidth;

    private struct Surface
    {
        public int w, h, row, left, right;
    }

    private class Plat
    {
        public float left, right, y;
        public float Center { get { return (left + right) * 0.5f; } }
        public float Width { get { return right - left; } }
    }

    private static Transform gPlatforms, gHazards, gDecor, gEnemies, gPotions, gSky, gWalls;
    private static Plat prev;
    private static int platformCount;
    private static float minX, maxX, minY, maxY;
    private static StringBuilder log;
    private static List<Rect> reserved;
    private static List<Plat> bigPlatforms;
    private static Dictionary<string, Scene> sourceScenes;

    // =========================================================
    // ENTRY
    // =========================================================

    [MenuItem("Tools/Level 11/Build Ancient Temple")]
    public static void BuildMenu()
    {
        Debug.Log(Build());
    }

    public static string Build()
    {
        Scene scene = SceneManager.GetActiveScene();

        if (scene.name != "Level 11")
            return "Open the Level 11 scene first (the open scene is '" + scene.name + "').";

        LoadAssets();

        log = new StringBuilder();
        reserved = new List<Rect>();
        bigPlatforms = new List<Plat>();
        sourceScenes = new Dictionary<string, Scene>();
        platformCount = 0;
        minX = minY = float.MaxValue;
        maxX = maxY = float.MinValue;

        RemoveOldContent(scene);

        gSky = Group("Background");
        gDecor = Group("Decorations");
        gPlatforms = Group("Platform");
        gHazards = Group("Hazards");
        gPotions = Group("Bottle");
        gEnemies = Group("Enemies");
        gWalls = Group("Walls");

        // ===== 1. TEMPLE GATE ======================================
        Plat gate1 = Place(0, 0f, 0f, 4.0f, false, "Temple Gate (a)", false);
        prev = gate1;
        Plat gate2 = Chain(44, -0.2f, 0.0f, 3.6f, true, "Temple Gate (b)");

        Decor(15, gate1.left + 1.2f, gate1.y, 2.6f);
        Decor(16, gate1.left - 0.3f, gate1.y, 3.2f);
        Decor(14, gate1.Center + 0.4f, gate1.y, 2.6f, false, 0.05f);
        Decor(18, gate1.right - 0.8f, gate1.y, 3.0f);
        Decor(17, gate2.Center, gate2.y, 2.4f, false, 0.05f);
        Decor(15, gate2.right - 1.4f, gate2.y, 2.6f, true);
        Decor(29, gate2.right + 0.1f, gate2.y, 3.2f);

        Plat s1a = Chain(2, 3.4f, 0.8f, 3.6f, false, "Temple Step 1");
        Plat s1b = Chain(7, 3.4f, 0.8f, 3.6f, false, "Temple Step 2");
        Gem(53, s1a.Center + 0.4f, s1a.y + 3.3f, 1.5f);

        // ===== 2. ARROW GALLERY ====================================
        Plat a1 = Chain(43, 3.4f, 0.4f, 3.6f, false, "Arrow Gallery 1");
        Plat a2 = Chain(2, 3.4f, 0.0f, 3.6f, false, "Arrow Gallery 2");
        Plat a3 = Chain(43, 3.4f, 0.6f, 3.6f, true, "Arrow Gallery 3");
        Plat h1a = Chain(44, 3.4f, -0.4f, 3.6f, false, "Arrow Hall (a)");
        Plat h1b = Chain(0, -0.2f, 0.0f, 3.6f, true, "Arrow Hall (b)");

        Launcher(22, a2.right - 0.9f, a2.y, 2.2f, true, 2.6f, 0.0f);
        Launcher(21, a3.right - 0.9f, a3.y, 2.2f, true, 2.9f, 1.1f);
        Launcher(22, h1b.right - 1.0f, h1b.y, 2.2f, true, 2.4f, 0.6f);
        Skeleton(h1a.Center, h1a.y, h1a.left + 1.4f, h1b.right - 3.2f);
        Potion(h1b.left + 1.6f, h1b.y);
        Decor(20, a1.left + 0.4f, a1.y, 3.0f);
        Decor(19, h1a.left + 0.5f, h1a.y, 3.0f);
        Decor(14, h1b.Center, h1b.y, 2.6f, false, 0.05f);

        // ===== 3. SWINGING HALL ====================================
        Plat m1 = Chain(0, 4.0f, 0.2f, 3.6f, false, "Mace Hall 1");
        Plat m2 = Chain(2, 4.2f, 0.4f, 3.6f, true, "Mace Hall 2");
        Plat m3 = Chain(43, 4.2f, 0.0f, 3.6f, false, "Mace Hall 3");
        Plat m4 = Chain(7, 4.2f, 0.6f, 3.6f, true, "Mace Hall 4");
        Plat m5 = Chain(0, 4.2f, 0.2f, 3.6f, false, "Mace Hall 5");

        Mace(12, (m1.right + m2.left) * 0.5f, (m1.y + m2.y) * 0.5f, 2.2f, 0.00f, 3.0f, 52f, 12f);
        Mace(11, (m2.right + m3.left) * 0.5f, (m2.y + m3.y) * 0.5f, 2.2f, 0.35f, 3.3f, 55f, 12f);
        Mace(12, (m3.right + m4.left) * 0.5f, (m3.y + m4.y) * 0.5f, 2.2f, 0.70f, 2.8f, 50f, 12f);
        Mace(11, (m4.right + m5.left) * 0.5f, (m4.y + m5.y) * 0.5f, 2.2f, 0.15f, 3.1f, 55f, 12f);
        Potion(m3.Center, m3.y);
        Decor(14, m1.left + 0.6f, m1.y, 2.6f, false, 0.05f);
        Decor(15, m5.right - 1.2f, m5.y, 2.6f, true);

        // ===== 4. FLAME CHAMBER ====================================
        Plat f1 = Chain(0, 3.8f, 0.0f, 3.8f, false, "Flame Chamber (a)");
        Plat f2 = Chain(44, -0.2f, 0.0f, 3.6f, true, "Flame Chamber (b)");
        Plat f3 = Chain(0, -0.2f, 0.0f, 3.6f, true, "Flame Chamber (c)");

        Flame(f1.Center + 1.5f, f1.y, 2.2f, 0.00f);
        Flame(f2.Center + 0.2f, f2.y, 2.2f, 0.33f);
        Flame(f3.Center - 0.6f, f3.y, 2.2f, 0.66f);
        Skeleton(f2.Center - 1.8f, f2.y, f1.left + 1.4f, f3.right - 1.4f);
        Skeleton(f3.Center + 1.6f, f3.y, f1.left + 1.4f, f3.right - 1.4f);
        Potion(f3.right - 1.2f, f3.y);
        Decor(14, f1.left + 0.6f, f1.y, 2.6f, false, 0.05f);
        Decor(17, f3.right - 0.6f, f3.y, 2.4f, false, 0.05f);
        Decor(20, f2.Center - 0.6f, f2.y, 3.0f);

        // ===== 5. SAW BRIDGE =======================================
        Plat r1 = Chain(2, 3.6f, 0.4f, 3.6f, false, "Saw Approach 1");
        Plat r2 = Chain(43, 3.4f, 0.4f, 3.6f, true, "Saw Approach 2");
        Plat b1 = Chain(0, 3.6f, 0.0f, 3.8f, false, "Saw Bridge (a)");
        Plat b2 = Chain(44, -0.2f, 0.0f, 3.6f, true, "Saw Bridge (b)");
        Plat b3 = Chain(0, -0.2f, 0.0f, 3.8f, true, "Saw Bridge (c)");

        RollingLog(b1.left + 2.4f, b1.y, 2.0f, 10.5f, 2.6f);
        Saw(b2.Center - 0.5f, b2.y + 1.5f, 1.8f, new Vector2(0f, 3.0f), 2.8f, 10f);
        Goblin(b1.Center + 2.4f, b1.y, b1.left + 1.2f, b3.right - 1.2f);
        Goblin(b3.Center - 0.5f, b3.y, b1.left + 1.2f, b3.right - 1.2f);
        Potion(b3.right - 1.2f, b3.y);
        Decor(19, b1.left + 0.4f, b1.y, 3.0f);
        Decor(14, b3.right - 0.5f, b3.y, 2.6f, true, 0.05f);

        // ===== 6. PORTAL CHASM =====================================
        Plat pc1 = Chain(0, 4.0f, 0.0f, 3.8f, false, "Portal Ledge (a)");
        Plat pc2 = Chain(44, 26.0f, 0.0f, 3.6f, true, "Portal Ledge (b)");

        Transform portalB = Portal(pc2.left + 1.8f, pc2.y, 2.6f, false, null, "Portal Exit");
        Portal(pc1.right - 1.8f, pc1.y, 2.6f, true, portalB, "Portal Entrance");

        Gem(53, pc1.right + 6.0f, pc1.y + 4.0f, 1.8f);
        Gem(53, pc1.right + 13.0f, pc1.y + 7.0f, 2.0f);
        Gem(53, pc1.right + 20.0f, pc1.y + 4.5f, 1.8f);
        Decor(14, pc1.left + 0.6f, pc1.y, 2.6f, false, 0.05f);
        Decor(14, pc2.right - 0.6f, pc2.y, 2.6f, true, 0.05f);

        // ===== 7. THE CLIMB ========================================
        Plat c1 = Chain(43, 3.6f, 0.2f, 3.6f, false, "Climb 1");
        Spring(c1.Center, c1.y, 2.2f);
        Plat c2 = Chain(2, 6.0f, 5.0f, 3.6f, true, "Climb 2");
        Spring(c2.Center, c2.y, 2.2f);
        Plat c3 = Chain(43, 6.0f, 5.0f, 3.6f, false, "Climb 3");
        Potion(c3.Center + 1.0f, c3.y);
        Decor(14, c3.left + 0.4f, c3.y, 2.6f, false, 0.05f);

        // a platform that glides across the gap to the terrace
        Plat ferryStart = Place(59, c3.right + 3.0f + 1.9f, c3.y, 3.8f, false, "Temple Ferry", false);
        AddMoving(ferryStart, new Vector2(12.0f, 0f), 3.0f, 0.7f, 0f);
        prev = new Plat { left = ferryStart.left + 12.0f, right = ferryStart.right + 12.0f, y = c3.y };

        Plat t1 = Chain(0, 3.0f, 0.0f, 3.8f, false, "Spider Terrace (a)");
        Plat t2 = Chain(44, -0.2f, 0.0f, 3.6f, true, "Spider Terrace (b)");
        Plat t3 = Chain(0, -0.2f, 0.0f, 3.8f, true, "Spider Terrace (c)");
        Spider(t1.Center + 1.0f, t1.y, t1.left + 1.3f, t3.right - 1.3f);
        Spider(t3.Center - 1.0f, t3.y, t1.left + 1.3f, t3.right - 1.3f);
        Potion(t2.Center, t2.y);
        Decor(15, t1.left + 0.8f, t1.y, 2.6f);
        Decor(14, t3.right - 0.6f, t3.y, 2.6f, true, 0.05f);

        // ===== 8. GUARDIAN HALL ====================================
        Plat g1 = Chain(59, 3.6f, -2.0f, 3.6f, false, "Crumbling Stair 1", true);
        FallingStone(g1.Center, g1.y, 8.0f);
        Plat g2 = Chain(2, 3.4f, -2.0f, 3.6f, false, "Crumbling Stair 2", true);
        Plat g3 = Chain(7, 3.4f, -2.0f, 3.6f, true, "Crumbling Stair 3", true);
        FallingStone(g3.Center, g3.y, 8.0f);

        Plat w1 = Chain(0, 3.6f, -1.5f, 3.8f, false, "Guardian Hall 1");
        Plat w2 = Chain(44, -0.2f, 0.0f, 3.6f, true, "Guardian Hall 2");
        Plat w3 = Chain(0, -0.2f, 0.0f, 3.8f, false, "Guardian Hall 3");
        Plat w4 = Chain(44, -0.2f, 0.0f, 3.6f, true, "Guardian Hall 4");
        Plat w5 = Chain(0, -0.2f, 0.0f, 3.8f, false, "Guardian Hall 5");

        float hallLeft = w1.left;
        float hallRight = w5.right;

        Skeleton(w2.Center, w2.y, hallLeft + 1.4f, hallRight - 1.4f);
        Skeleton(w4.Center, w4.y, hallLeft + 1.4f, hallRight - 1.4f);
        Ghost(w3.Center - 1.5f, w3.y + 1.5f, hallLeft + 1.0f, hallRight - 1.0f);
        Ghost(w4.Center + 3.0f, w4.y + 1.5f, hallLeft + 1.0f, hallRight - 1.0f);
        Goblin(w5.Center - 1.0f, w5.y, hallLeft + 1.4f, hallRight - 1.4f);
        Potion(w1.Center + 1.0f, w1.y);
        Potion(w3.Center + 0.5f, w3.y);

        float gateX = hallRight - 3.2f;
        Gate(gateX, w5.y);

        for (int i = 0; i < 6; i++)
            Decor(i % 2 == 0 ? 14 : 17, hallLeft + 2.0f + i * 5.6f, w1.y, 2.6f, i % 2 == 1, 0.05f);

        Decor(15, hallLeft + 0.8f, w1.y, 3.0f);
        Decor(15, w5.right - 6.0f, w5.y, 3.0f, true);
        Decor(16, w3.Center - 3.0f, w3.y, 3.2f);
        Decor(29, w4.Center + 1.0f, w4.y, 3.2f);

        // ---------------------------------------------------------
        // FINISHING TOUCHES
        // ---------------------------------------------------------
        DecorateBigPlatforms();
        BuildSky();
        BuildWallsAndBounds(gate1, gateX);
        PlacePlayerAndCamera(gate1);
        SetMusic();
        CloseSourceScenes();

        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene);

        log.AppendLine("platforms: " + platformCount + " | level spans x " + minX.ToString("0") + " .. " + maxX.ToString("0") + ", y " + minY.ToString("0") + " .. " + maxY.ToString("0") + " | hall x " + hallLeft.ToString("0") + " .. " + hallRight.ToString("0") + " | door x " + gateX.ToString("0.0"));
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

            if (s != null && s.name.StartsWith("Temple_"))
                sprites[int.Parse(s.name.Substring(7))] = s;
        }

        byte[] bytes = System.IO.File.ReadAllBytes(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", SheetPath)));
        Texture2D t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        ImageConversion.LoadImage(t, bytes);
        pixels = t.GetPixels32();
        sheetWidth = t.width;
        Object.DestroyImmediate(t);

        surfaces = new Dictionary<int, Surface>();
    }

    // The ice (here: stone) you actually stand on: the height shared by the MOST columns of the
    // piece, and the longest unbroken stretch at that height. Crystals, vines and spikes sticking
    // up are narrow and ignored.
    private static Surface Measure(int idx)
    {
        Surface cached;

        if (surfaces.TryGetValue(idx, out cached))
            return cached;

        Sprite sp = sprites[idx];
        int x0 = (int)sp.rect.x, y0 = (int)sp.rect.y, w = (int)sp.rect.width, h = (int)sp.rect.height;

        int[] top = new int[w];

        for (int x = 0; x < w; x++)
        {
            top[x] = -1;

            for (int y = h - 1; y >= 0; y--)
            {
                if (pixels[(y0 + y) * sheetWidth + x0 + x].a > 90)
                {
                    top[x] = y;
                    break;
                }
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

            if (best >= w * 0.55f)
            {
                bodyRow = y; bodyL = bestL; bodyR = bestR;
                break;
            }
        }

        int span = bodyR - bodyL + 1;
        int bins = h / 6 + 2;
        int[] histogram = new int[bins];

        for (int x = bodyL; x <= bodyR; x++)
        {
            if (top[x] >= 0)
                histogram[top[x] / 6]++;
        }

        int level = bodyRow;
        int bestCount = 0, bestBin = -1;

        for (int b = bins - 1; b >= 1; b--)
        {
            int count = histogram[b] + histogram[b - 1];

            if (count > bestCount)
            {
                bestCount = count;
                bestBin = b;
            }
        }

        if (bestBin >= 1 && bestCount >= span * 0.25f)
        {
            List<int> inBin = new List<int>();

            for (int x = bodyL; x <= bodyR; x++)
            {
                if (top[x] >= (bestBin - 1) * 6 && top[x] <= bestBin * 6 + 5)
                    inBin.Add(top[x]);
            }

            inBin.Sort();
            level = inBin[inBin.Count / 2];
        }

        int left = bodyL, right = bodyR;
        int bestLength = 0, runStart = -1;

        for (int x = bodyL; x <= bodyR + 1; x++)
        {
            bool ok = x <= bodyR && top[x] >= level - 8;

            if (ok && runStart < 0)
                runStart = x;

            if (!ok && runStart >= 0)
            {
                if (x - runStart > bestLength)
                {
                    bestLength = x - runStart;
                    left = runStart;
                    right = x - 1;
                }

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
                           "Ice Hazards", "Ice Potions", "Ice Enemies", "Ice Walls" };

        int removed = 0;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (System.Array.IndexOf(names, root.name) >= 0 || root.name.StartsWith("Bottle"))
            {
                Object.DestroyImmediate(root);
                removed++;
            }
        }

        log.AppendLine("removed " + removed + " old objects");
    }

    private static Transform Group(string name)
    {
        GameObject g = new GameObject(name);
        return g.transform;
    }

    private static void Track(float x, float y)
    {
        minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x);
        minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y);
    }

    private static void SetNumber(Object target, string property, float value)
    {
        SerializedObject so = new SerializedObject(target);
        SerializedProperty p = so.FindProperty(property);

        if (p == null)
        {
            log.AppendLine("  (property '" + property + "' not found on " + target.GetType().Name + ")");
            return;
        }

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
        foreach (Rect q in reserved)
        {
            if (q.Overlaps(r))
                return false;
        }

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

        if (crumble)
            go.AddComponent<CrumblingIcePlatform>();

        Plat p = new Plat();
        p.left = surfaceCenterX - width * 0.5f;
        p.right = surfaceCenterX + width * 0.5f;
        p.y = surfaceY;

        Track(p.left, surfaceY);
        Track(p.right, surfaceY);
        platformCount++;

        if (width >= 6f && !name.StartsWith("Temple Ferry"))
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

    // A pendulum: a spiked mace on a chain that swings across the gap below it
    private static void Mace(int idx, float pivotX, float surfaceY, float scale, float phase, float period, float angle, float damage)
    {
        Sprite sp = sprites[idx];
        float u = scale / 100f;
        float w = sp.rect.width, h = sp.rect.height;

        // the ball hangs about 0.6 above the stone at the lowest point of the swing
        float pivotY = surfaceY + h * u + 0.6f;

        GameObject pivot = new GameObject("Swinging Mace");
        pivot.transform.SetParent(gHazards, false);
        pivot.transform.position = new Vector3(pivotX, pivotY, 0f);

        SwingingMace swing = pivot.AddComponent<SwingingMace>();
        swing.maxAngle = angle;
        swing.period = period;
        swing.phase = phase;

        GameObject body = SpriteObject(pivot.transform, "Mace", idx, new Vector2(pivotX, pivotY - h * 0.5f * u), scale, OrderSolid, false);

        BoxCollider2D box = body.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(w * 0.85f / 100f, h * 0.36f / 100f);
        box.offset = new Vector2(0f, -h * 0.32f / 100f);

        AddTrap(body, damage);

        // the ceiling stone it hangs from
        SpriteObject(gDecor, "Mace Anchor", 5, new Vector2(pivotX, pivotY + 0.7f), 1.5f, OrderBackDecor, false);

        Track(pivotX, pivotY + 1.5f);
    }

    // A wall trap that fires an arrow now and then
    private static void Launcher(int idx, float centerX, float baseY, float scale, bool faceLeft, float interval, float delay)
    {
        Sprite sp = sprites[idx];
        float u = scale / 100f;
        float w = sp.rect.width, h = sp.rect.height;

        float centerY = baseY + (h * 0.5f - 2f) * u;
        GameObject go = SpriteObject(gHazards, "Arrow Launcher", idx, new Vector2(centerX, centerY), scale, OrderSolid, faceLeft);

        ArrowLauncher launcher = go.AddComponent<ArrowLauncher>();
        launcher.direction = faceLeft ? -1 : 1;
        launcher.interval = interval;
        launcher.initialDelay = delay;
        launcher.damage = 10f;
        launcher.muzzle = new Vector2((faceLeft ? -1f : 1f) * (w * 0.5f * u + 0.4f), 0.1f);

        Reserve(centerX, centerY, w * u + 1f, h * u);
    }

    // A fire trap with a rhythm: off, warning, burning
    private static void Flame(float centerX, float baseY, float scale, float phase)
    {
        Sprite sp = sprites[48];
        float u = scale / 100f;
        float w = sp.rect.width, h = sp.rect.height;

        float centerY = baseY + (h * 0.5f - 2f) * u;
        GameObject go = SpriteObject(gHazards, "Flame Jet", 48, new Vector2(centerX, centerY), scale, OrderSolid, false);

        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(w * 0.92f / 100f, h * 0.55f / 100f);

        AddTrap(go, 12f, 0.5f);

        FlameJet jet = go.AddComponent<FlameJet>();
        jet.phase = phase;

        Reserve(centerX, centerY, w * u, h * u);
        Track(centerX, baseY);
    }

    // The spring: launches you upward
    private static void Spring(float centerX, float baseY, float scale)
    {
        Sprite sp = sprites[33];
        float u = scale / 100f;
        float w = sp.rect.width, h = sp.rect.height;

        float centerY = baseY + (h * 0.5f - 2f) * u;
        GameObject go = SpriteObject(gHazards, "Bounce Pad", 33, new Vector2(centerX, centerY), scale, OrderSolid, false);

        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(w * 0.8f / 100f, h * 0.6f / 100f);
        box.offset = new Vector2(0f, h * 0.05f / 100f);

        go.AddComponent<BouncePad>();

        Reserve(centerX, centerY, w * u + 1f, h * u);
    }

    // A blue portal door. The entrance carries you to the exit.
    private static Transform Portal(float centerX, float baseY, float scale, bool teleports, Transform destination, string name)
    {
        Sprite sp = sprites[30];
        float u = scale / 100f;
        float w = sp.rect.width, h = sp.rect.height;

        float centerY = baseY + (h * 0.5f - 2f) * u;
        GameObject go = SpriteObject(gHazards, name, 30, new Vector2(centerX, centerY), scale, OrderBackDecor + 1, false);

        if (teleports)
        {
            BoxCollider2D box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(w * 0.3f / 100f, h * 0.55f / 100f);
            box.offset = new Vector2(0f, -h * 0.05f / 100f);

            Teleporter t = go.AddComponent<Teleporter>();
            t.destination = destination;
            t.arrivalOffset = new Vector2(0f, 1.3f);
        }

        GameObject glow = new GameObject("Portal Glow");
        glow.transform.SetParent(go.transform, false);
        glow.transform.localPosition = new Vector3(0f, -0.1f, 0f);
        glow.transform.localScale = new Vector3(1.0f, 1.25f, 1f);

        SpriteRenderer gsr = glow.AddComponent<SpriteRenderer>();
        gsr.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        gsr.color = new Color(0.35f, 0.7f, 1f, 0.55f);
        gsr.sortingOrder = OrderBackDecor + 2;

        FloatBob pulse = glow.AddComponent<FloatBob>();
        pulse.amplitude = 0f;
        pulse.pulse = 0.08f;
        pulse.speed = 2.4f;

        Reserve(centerX, centerY, w * u, h * u);

        return go.transform;
    }

    // A spinning saw blade that patrols
    private static void Saw(float centerX, float centerY, float scale, Vector2 travel, float speed, float damage)
    {
        Sprite sp = sprites[13];

        GameObject go = new GameObject("Spinning Saw");
        go.transform.SetParent(gHazards, false);
        go.transform.position = new Vector3(centerX, centerY, 0f);

        CircleCollider2D circle = go.AddComponent<CircleCollider2D>();
        circle.isTrigger = true;
        circle.radius = Mathf.Min(sp.rect.width, sp.rect.height) * 0.42f / 100f * scale;

        AddTrap(go, damage);

        // the picture spins; the harmful part patrols
        GameObject blade = SpriteObject(go.transform, "Blade", 13, new Vector2(centerX, centerY), scale, OrderSolid, false);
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

    // A spiked log that rolls back and forth along the ground
    private static void RollingLog(float startX, float baseY, float scale, float distance, float speed)
    {
        Sprite sp = sprites[23];
        float u = scale / 100f;
        float w = sp.rect.width, h = sp.rect.height;

        float centerY = baseY + (h * 0.5f - 2f) * u;
        GameObject go = SpriteObject(gHazards, "Rolling Spiked Log", 23, new Vector2(startX, centerY), scale, OrderSolid, false);

        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(w * 0.9f / 100f, h * 0.8f / 100f);

        AddTrap(go, 9f);

        MovingIcePlatform m = go.AddComponent<MovingIcePlatform>();
        m.travel = new Vector2(distance, 0f);
        m.speed = speed;
        m.pauseAtEnds = 0.4f;

        Reserve(startX + distance * 0.5f, centerY, distance + w * u, h * u);
        Track(startX + distance, baseY);
    }

    // A stone block hanging from the ceiling that drops when you walk beneath it
    private static void FallingStone(float centerX, float groundY, float hangHeight)
    {
        float hangTop = groundY + hangHeight;

        float anchorHeight = sprites[31].rect.height / 100f * 2.4f;
        SpriteObject(gDecor, "Stone Anchor", 31, new Vector2(centerX, hangTop + anchorHeight * 0.5f), 2.4f, OrderBackDecor, false);

        float stoneScale = 2.0f;
        float stoneHeight = sprites[36].rect.height / 100f * stoneScale;
        GameObject go = SpriteObject(gHazards, "Falling Stone", 36, new Vector2(centerX, hangTop - stoneHeight * 0.5f + 0.1f), stoneScale, OrderSolid, false);

        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(sprites[36].rect.width * 0.8f / 100f, sprites[36].rect.height * 0.85f / 100f);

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

            if (!IsClear(area))
                continue;

            GameObject go = SpriteObject(gDecor, "Decor Temple_" + idx.ToString("00"), idx, new Vector2(cx, baseY + (sp.rect.height * 0.5f - 3f) * u), scale, OrderBackDecor, flip);

            if (pulse > 0f)
            {
                FloatBob bob = go.AddComponent<FloatBob>();
                bob.amplitude = 0f;
                bob.pulse = pulse;
                bob.speed = 3.2f;
            }

            return;
        }

        log.AppendLine("  (decoration Temple_" + idx.ToString("00") + " near x=" + centerX.ToString("0") + " left out: no clear space)");
    }

    private static void Gem(int idx, float x, float y, float scale)
    {
        GameObject go = SpriteObject(gDecor, "Floating Crystal", idx, new Vector2(x, y), scale, OrderBackDecor + 1, false);

        FloatBob bob = go.AddComponent<FloatBob>();
        bob.amplitude = 0.3f;
        bob.speed = 1.4f;
        bob.pulse = 0.04f;
    }

    // Pillars, braziers, banners and statues along the wide platforms (scenery only)
    private static void DecorateBigPlatforms()
    {
        int[] pieces = { 20, 19, 29, 16, 18, 17, 14 };
        System.Random rnd = new System.Random(1111);

        for (int i = 0; i < bigPlatforms.Count; i++)
        {
            Plat p = bigPlatforms[i];

            Decor(pieces[rnd.Next(pieces.Length)], p.left + p.Width * 0.14f, p.y, 2.8f, rnd.Next(2) == 0);
            Decor(pieces[rnd.Next(pieces.Length)], p.right - p.Width * 0.12f, p.y, 2.8f, rnd.Next(2) == 0);
        }
    }

    // =========================================================
    // ENEMIES (copies of the ones already set up in your levels) AND POTIONS
    // =========================================================

    private static Scene GetSource(string path)
    {
        Scene s;

        if (!sourceScenes.TryGetValue(path, out s))
        {
            s = SceneManager.GetSceneByPath(path);

            if (!s.isLoaded)
                s = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);

            sourceScenes[path] = s;
        }

        return s;
    }

    private static void CloseSourceScenes()
    {
        foreach (KeyValuePair<string, Scene> kv in sourceScenes)
        {
            if (kv.Value.isLoaded && kv.Value.name != "Level 11")
                EditorSceneManager.CloseScene(kv.Value, true);
        }

        SceneManager.SetActiveScene(SceneManager.GetSceneByName("Level 11"));
    }

    // Copies an enemy that is already in another level (same health, damage, health bar, hitboxes)
    private static GameObject CloneEnemy(string scenePath, System.Type ai, string name, float x, float y, float leashMin, float leashMax, float reserveW, float reserveH)
    {
        Scene src = GetSource(scenePath);
        SceneManager.SetActiveScene(SceneManager.GetSceneByName("Level 11"));

        GameObject template = null;

        foreach (GameObject root in src.GetRootGameObjects())
        {
            Component c = root.GetComponentInChildren(ai, true);

            if (c != null)
            {
                template = c.gameObject;
                break;
            }
        }

        if (template == null)
        {
            log.AppendLine("no " + ai.Name + " found in " + scenePath);
            return null;
        }

        Vector3 world = template.transform.lossyScale;

        GameObject go = Object.Instantiate(template);
        go.name = name;
        go.transform.SetParent(gEnemies, false);
        go.transform.position = new Vector3(x, y, 0f);
        go.transform.localScale = new Vector3(world.x, world.y, 1f);
        go.tag = "Enemy";
        go.layer = LayerMask.NameToLayer("Enemy");

        // the game's standard health and damage for this kind of enemy
        System.Type tool = System.Type.GetType("GameBalanceTool, Assembly-CSharp-Editor");

        if (tool != null)
        {
            object table = tool.GetMethod("Table", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).Invoke(null, null);
            tool.GetMethod("ApplyTo", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).Invoke(null, new object[] { go, table });
        }

        EnemyLeash leash = go.AddComponent<EnemyLeash>();
        leash.minX = leashMin;
        leash.maxX = leashMax;

        Reserve(x, y, reserveW, reserveH);

        return go;
    }

    private static void Skeleton(float x, float surfaceY, float leashMin, float leashMax)
    {
        CloneEnemy("Assets/Scenes/Level 9.unity", typeof(SkeletonAI), "Temple Skeleton", x, surfaceY + 3.0f, leashMin, leashMax, 4.0f, 4.6f);
    }

    private static void Goblin(float x, float surfaceY, float leashMin, float leashMax)
    {
        CloneEnemy("Assets/Scenes/Level 3.unity", typeof(GoblinEnemy), "Temple Goblin", x, surfaceY + 3.0f, leashMin, leashMax, 3.6f, 4.2f);
    }

    private static void Spider(float x, float surfaceY, float leashMin, float leashMax)
    {
        CloneEnemy("Assets/Scenes/Level 3.unity", typeof(SpiderAI), "Temple Spider", x, surfaceY + 3.0f, leashMin, leashMax, 4.0f, 4.0f);
    }

    private static void Ghost(float x, float y, float leashMin, float leashMax)
    {
        CloneEnemy("Assets/Scenes/Level 9.unity", typeof(GhostAI), "Temple Ghost", x, y + 1.5f, leashMin, leashMax, 3.6f, 3.6f);
    }

    private static void Potion(float x, float surfaceY)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PotionPath);

        if (prefab == null)
        {
            log.AppendLine("MISSING PREFAB " + PotionPath);
            return;
        }

        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, gPotions);
        go.name = "Health Potion";
        go.transform.position = new Vector3(x, surfaceY + 1.1f, 0f);

        FloatBob bob = go.AddComponent<FloatBob>();
        bob.amplitude = 0.14f;
        bob.speed = 2.0f;

        Reserve(x, surfaceY + 1.1f, 1.6f, 2.0f);
    }

    // =========================================================
    // THE EXIT DOOR
    // =========================================================

    private static void Gate(float x, float surfaceY)
    {
        Scene scene = SceneManager.GetActiveScene();
        GameObject exit = null;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == "Checkpoint")
                exit = root;
        }

        if (exit == null)
        {
            log.AppendLine("no 'Checkpoint' (exit) object found");
            return;
        }

        float scale = 3.4f;
        Sprite door = sprites[64];

        for (int i = exit.transform.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(exit.transform.GetChild(i).gameObject);

        float centerY = surfaceY + (door.rect.height * 0.5f - 3f) / 100f * scale;
        exit.transform.position = new Vector3(x, centerY, 0f);
        exit.transform.localScale = new Vector3(scale, scale, 1f);

        SpriteRenderer sr = exit.GetComponent<SpriteRenderer>();
        sr.sprite = door;
        sr.sortingOrder = OrderSolid;
        sr.flipX = false;

        BoxCollider2D box = exit.GetComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(0.9f, 1.2f);
        box.offset = new Vector2(0f, -0.1f);

        // on to Level 12
        FinishPoint fp = exit.GetComponent<FinishPoint>();
        SetNumber(fp, "goNextLevel", 1f);

        SerializedObject so = new SerializedObject(fp);
        so.FindProperty("levelName").stringValue = "Level 12";
        so.ApplyModifiedPropertiesWithoutUndo();

        GameObject glow = new GameObject("Door Glow");
        glow.transform.SetParent(exit.transform, false);
        glow.transform.localPosition = new Vector3(0f, -0.1f, 0f);
        glow.transform.localScale = new Vector3(1.0f, 1.3f, 1f);

        SpriteRenderer gsr = glow.AddComponent<SpriteRenderer>();
        gsr.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        gsr.color = new Color(1f, 0.8f, 0.35f, 0.5f);
        gsr.sortingOrder = OrderPlatform;

        FloatBob pulse = glow.AddComponent<FloatBob>();
        pulse.amplitude = 0f;
        pulse.pulse = 0.07f;
        pulse.speed = 2.2f;

        Reserve(x, centerY, 6.0f, 6.5f);

        Gem(53, x - 3.4f, surfaceY + 3.6f, 1.5f);
        Gem(53, x + 3.4f, surfaceY + 4.1f, 1.5f);
        Decor(14, x - 4.0f, surfaceY, 2.8f, false, 0.05f);
        Decor(14, x + 4.0f, surfaceY, 2.8f, true, 0.05f);

        Track(x, surfaceY);
    }

    // =========================================================
    // BACKGROUND (static tiles, like the other levels)
    // =========================================================

    private static void BuildSky()
    {
        Sprite sky = null;

        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(BackgroundPath))
        {
            Sprite s = o as Sprite;
            if (s != null) sky = s;
        }

        if (sky == null)
        {
            log.AppendLine("background sprite not found");
            return;
        }

        float scale = 5.0f;
        float tileWidth = sky.rect.width / 100f * scale;
        float centerX = (minX + maxX) * 0.5f;
        float centerY = 10f;

        // mirrored neighbours, so the pillars at the edges of the picture meet each other
        for (int k = -2; k <= 2; k++)
        {
            GameObject tile = new GameObject("Background " + (k + 3));
            tile.transform.SetParent(gSky, false);
            tile.transform.position = new Vector3(centerX + k * tileWidth, centerY, 5f);
            tile.transform.localScale = new Vector3(scale, scale, 1f);

            SpriteRenderer sr = tile.AddComponent<SpriteRenderer>();
            sr.sprite = sky;
            sr.sortingOrder = OrderSky;
            sr.flipX = (k % 2 != 0);
        }
    }

    // =========================================================
    // WALLS, CAMERA LIMITS, PLAYER, MUSIC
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
            if (root.name != "BOUNDMAN")
                continue;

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
            {
                root.transform.position = new Vector3(spawn.x, spawn.y, root.transform.position.z);
            }
            else if (root.name == "Respawn Point" || root.name == "SpawnPoint")
            {
                root.transform.position = new Vector3(spawn.x, spawn.y, 0f);
            }
        }
    }

    private static void SetMusic()
    {
        AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(MusicPath);

        if (clip == null)
        {
            log.AppendLine("music clip not found: " + MusicPath);
            return;
        }

        foreach (BackgroundMusic bm in Object.FindObjectsByType<BackgroundMusic>(FindObjectsSortMode.None))
        {
            SerializedObject so = new SerializedObject(bm);
            so.FindProperty("backgroundMusic").objectReferenceValue = clip;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
