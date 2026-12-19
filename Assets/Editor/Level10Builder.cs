using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// =============================================================
// LEVEL 10 BUILDER  -  CRYSTAL ICE REALM   (version 2)
//
// Builds the whole level into the open "Level 10" scene:
//   Tools > Level 10 > Build Crystal Ice Realm
//
// Built the way the other levels are:
//   - groups called Platform / Hazards / Decorations / Background /
//     Walls / Enemies / BOSS / Bottle
//   - every platform is a sprite + a BoxCollider2D on the Ground layer
//     (tag Ground), the collider fitted to the ice you can SEE
//   - enemies are drawn above the platforms, the player above both
//   - a static background made of mirrored tiles
//
// Every platform is placed by its measured walkable edge plus an
// exact gap, so the jumps are exactly as designed:
//   single jump : clears about 4.7 units across, climbs about 2.4
//   double jump : clears about 8 units across, climbs about 4.8
// Safe to run again: it removes what it built last time first.
// =============================================================

public static class Level10Builder
{
    // ---------------------------------------------------------
    // ASSETS
    // ---------------------------------------------------------
    private const string SheetPath = "Assets/Bladebound/Platform/CRYSTAL ICE REALM obstacle.png";
    private const string BackgroundPath = "Assets/Bladebound/Backgrounds/CRYSTAL ICE REALM BACKGROUND.png";
    private const string WolfPath = "Assets/Assets2/Frostwolf/Frostwolf/Prefab/Frostwolf.prefab";
    private const string WitchPath = "Assets/Assets2/FrostWitch/FrostWitch/Prefab/FrostWitch.prefab";
    private const string FangPath = "Assets/Assets2/FrostFang/FrostFang/Prefab/FrostFang.prefab";
    private const string PotionPath = "Assets/Bladebound/Prefabs/HealthPotion.prefab";
    private const string MusicPath = "Assets/Bladebound/Audio/music/geoffharvey-snow-is-coming-427915.mp3";

    // draw order (higher = on top). The player is 3.
    private const int OrderSky = -20;
    private const int OrderBackDecor = 0;
    private const int OrderPlatform = 1;
    private const int OrderSolid = 2;          // crates, hazards, potions, the exit gate
    private const int OrderEnemyBoost = 2;     // added to the enemy's own sprite orders (0 -> 2)

    private const float PlatformThickness = 0.9f;   // world units (Level 4's are about 1.2)

    private static Dictionary<int, Sprite> sprites;
    private static Dictionary<int, Surface> surfaces;
    private static Color32[] pixels;
    private static int sheetWidth;

    // the walkable top of a sprite, in sprite pixels (rows counted from the bottom)
    private struct Surface
    {
        public int w, h, row, left, right;
    }

    // the walkable top of a platform, in world units
    private class Plat
    {
        public float left, right, y;
        public float Center { get { return (left + right) * 0.5f; } }
        public float Width { get { return right - left; } }
    }

    private static Transform gPlatforms, gHazards, gDecor, gEnemies, gBoss, gPotions, gSky, gWalls;
    private static Plat prev;
    private static int platformCount;
    private static float minX, maxX, minY, maxY;
    private static StringBuilder log;
    private static List<Rect> reserved;
    private static List<Plat> bigPlatforms;

    // =========================================================
    // ENTRY
    // =========================================================

    [MenuItem("Tools/Level 10/Build Crystal Ice Realm")]
    public static void BuildMenu()
    {
        Debug.Log(Build());
    }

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
        gEnemies = Group("Enemies");
        gBoss = Group("BOSS");
        gWalls = Group("Walls");

        // ---------------------------------------------------------
        // THE LEVEL
        // ---------------------------------------------------------

        // ===== 1. GLACIER GATE =====================================
        Plat start = Place(9, 0f, 0f, 3.0f, false, "Start Platform", false);
        prev = start;

        Decor(17, start.left - 0.8f, start.y, 3.0f);                                // tall ice pillar behind the start
        Decor(71, start.left + 1.4f, start.y, 2.2f, false, 0.04f);                  // blue torches
        Decor(71, start.right - 1.2f, start.y, 2.2f, true, 0.04f);
        Decor(25, start.Center + 0.6f, start.y, 2.2f);

        Plat p1 = Chain(14, 3.6f, 0.6f, 3.4f, false, "Ice Step 1");
        Gem(58, p1.Center, p1.y + 3.2f, 1.7f);

        // wolf #1 : a wide arena so it can actually move
        Plat w1a = Chain(9, 3.6f, -0.2f, 3.4f, false, "Wolf Arena 1 (a)");
        Plat w1b = Chain(9, -0.2f, 0.0f, 3.4f, true, "Wolf Arena 1 (b)");
        Crate(44, w1a.left + 3.8f, w1a.y, 2.2f);
        Wolf((w1a.right + w1b.left) * 0.5f + 1.5f, w1a.y, w1a.left + 1.9f, w1b.right - 1.9f);
        Decor(26, w1b.right - 0.6f, w1b.y, 3.0f);
        Decor(28, w1a.left + 0.5f, w1a.y, 3.0f);

        Plat p3 = Chain(15, 3.8f, 1.0f, 3.6f, false, "Ice Step 2");
        Plat p4 = Chain(3, 3.6f, 1.0f, 3.6f, false, "Ice Step 3");
        IcicleTrap(p4.Center, p4.y, 8.5f, 16, 21);
        Plat p5 = Chain(2, 3.8f, 0.9f, 3.6f, false, "Ice Step 4");
        Gem(60, p5.Center + 2.4f, p5.y + 3.4f, 1.6f);
        Plat p6 = Chain(52, 3.4f, 0.7f, 3.6f, false, "Ice Step 5");

        // rest area (potion + a witch), also wide
        Plat r1a = Chain(9, 3.8f, 0.4f, 3.4f, true, "Rest Platform (a)");
        Plat r1b = Chain(9, -0.2f, 0.0f, 3.2f, false, "Rest Platform (b)");
        Potion(r1a.left + 2.2f, r1a.y);
        Crate(48, r1a.Center + 1.2f, r1a.y, 2.0f);
        Crate(49, r1a.Center + 3.2f, r1a.y, 1.8f);
        Witch(r1b.right - 2.4f, r1b.y, r1a.left + 5.0f, r1b.right - 1.0f);
        Decor(28, r1a.left + 0.5f, r1a.y, 3.0f);
        Decor(37, r1b.right - 0.9f, r1b.y, 2.2f);

        // ===== 2. ICICLE GAUNTLET ==================================
        Plat p8 = Chain(40, 3.4f, 0.6f, 3.8f, false, "Crumbling 1", true);
        Plat p9 = Chain(36, 3.4f, 0.0f, 3.8f, false, "Crumbling 2", true);
        Plat p10 = Chain(12, 3.4f, 0.6f, 3.8f, false, "Ice Step 6");
        IcicleTrap(p10.Center, p10.y, 8.0f, 36, 24);
        Plat p11 = Chain(1, 3.6f, -0.6f, 3.8f, false, "Crumbling 3", true);
        Gem(61, p11.Center + 2.2f, p11.y + 3.0f, 1.5f);
        Plat p12 = Chain(18, 3.4f, 0.4f, 3.8f, false, "Ice Step 7");
        IcicleTrap(p12.Center, p12.y, 8.0f, 1, 19);

        // arena 1: two wolves on a long joined platform
        Plat a1 = Chain(9, 3.8f, 0.5f, 3.4f, false, "Arena 1 (a)");
        Plat a2 = Chain(9, -0.2f, 0.0f, 3.4f, true, "Arena 1 (b)");
        Spikes(43, (a1.right + a2.left) * 0.5f, a1.y, 1.7f, 8f);
        Wolf(a1.left + 3.4f, a1.y, a1.left + 1.9f, a2.right - 1.9f);
        Wolf(a2.right - 3.4f, a2.y, a1.left + 1.9f, a2.right - 1.9f);
        Potion(a2.right - 1.0f, a2.y);
        Decor(7, a1.left + 0.6f, a1.y, 3.2f);
        Decor(28, a2.right - 0.6f, a2.y, 3.2f, true);

        // ===== 3. THE ASCENT =======================================
        Plat p14 = Chain(5, 3.4f, 2.0f, 3.6f, false, "Ice Step 8");
        Gem(59, p14.Center + 2.2f, p14.y + 3.4f, 1.6f);
        Plat p15 = Chain(6, 3.4f, 2.0f, 3.6f, false, "Ice Step 9");
        SpikeBar(30, p15.right + 1.9f, p15.y + 3.3f, 1.3f, 10f);                        // a spiked bar hanging between the islands
        Plat p16 = Chain(14, 3.6f, 1.4f, 3.4f, false, "Lift Base");
        Decor(71, p16.left + 0.5f, p16.y, 2.0f, false, 0.04f);

        // the lift: a platform that carries you up 6 units
        Plat liftStart = Place(14, p16.right + 3.0f + 2.3f, p16.y, 3.4f, false, "Ice Lift", false);
        AddMoving(liftStart, new Vector2(0f, 6.0f), 2.4f, 0.8f, 0f);
        float liftTopY = p16.y + 6.0f;
        prev = new Plat { left = liftStart.left, right = liftStart.right, y = liftTopY };

        // the plateau: two witches
        Plat pl1 = Chain(9, 3.4f, 0.5f, 3.4f, false, "Plateau (a)");
        Plat pl2 = Chain(9, -0.2f, 0.0f, 3.2f, true, "Plateau (b)");
        Potion(pl1.left + 1.6f, pl1.y);
        Spikes(50, (pl1.right + pl2.left) * 0.5f, pl1.y, 1.6f, 8f);
        Crate(69, pl2.Center - 3.0f, pl2.y, 2.0f);
        Witch(pl1.right - 2.0f, pl1.y, pl1.left + 3.0f, pl2.right - 1.0f);
        Witch(pl2.right - 2.4f, pl2.y, pl1.left + 3.0f, pl2.right - 1.0f);
        Decor(26, pl1.Center - 1.0f, pl1.y, 3.2f);
        Decor(37, pl2.Center + 0.5f, pl2.y, 2.4f, true);

        // ===== 4. CRYSTAL CHASM ====================================
        Plat p20 = Chain(57, 3.6f, -2.0f, 3.4f, false, "Chasm Edge");
        Decor(29, p20.left + 0.5f, p20.y, 2.6f);

        // a platform that glides across the chasm, with a spinning ice-blade above it
        Plat ferryStart = Place(18, p20.right + 3.0f + 2.1f, p20.y, 3.8f, false, "Ice Ferry", false);
        AddMoving(ferryStart, new Vector2(13.0f, 0f), 3.0f, 0.7f, 0f);
        Blade(34, ferryStart.Center + 6.5f, p20.y + 4.0f, 2.0f, 12f);
        Gem(63, ferryStart.Center + 3.0f, p20.y + 5.5f, 1.4f);
        Gem(64, ferryStart.Center + 10.0f, p20.y + 5.0f, 1.4f);
        prev = new Plat { left = ferryStart.left + 13.0f, right = ferryStart.right + 13.0f, y = p20.y };

        // wolf #4 : wide landing
        Plat l1a = Chain(9, 3.2f, -0.4f, 3.4f, false, "Chasm Landing (a)");
        Plat l1b = Chain(9, -0.2f, 0.0f, 3.2f, true, "Chasm Landing (b)");
        Potion(l1b.right - 1.8f, l1b.y);
        Wolf(l1a.Center + 1.0f, l1a.y, l1a.left + 1.9f, l1b.right - 1.9f);
        Decor(28, l1a.left + 0.6f, l1a.y, 3.0f);

        Plat p23 = Chain(66, 3.4f, -3.2f, 3.6f, false, "Falling Stone 1", true);
        Plat p24 = Chain(70, 3.4f, -3.2f, 3.6f, false, "Falling Stone 2", true);
        Plat p25 = Chain(65, 3.4f, -3.2f, 3.6f, false, "Falling Stone 3", true);
        Gem(62, p24.Center, p24.y + 3.6f, 1.6f);

        // ===== 5. FROST FANG'S THRONE ==============================
        Plat landing = Chain(9, 3.6f, -3.0f, 3.4f, false, "Throne Landing");
        Potion(landing.Center, landing.y);
        Decor(71, landing.left + 0.6f, landing.y, 2.4f, false, 0.04f);
        Decor(71, landing.right - 0.6f, landing.y, 2.4f, true, 0.04f);

        Plat arenaFirst = Chain(9, 3.6f, 0.0f, 3.6f, false, "Throne Arena 1");
        Plat arenaLast = arenaFirst;
        bool flip = true;
        for (int i = 2; i <= 5; i++)
        {
            arenaLast = Chain(9, -0.2f, 0.0f, 3.6f, flip, "Throne Arena " + i);
            flip = !flip;
        }

        float arenaLeft = arenaFirst.left;
        float arenaRight = arenaLast.right;
        float arenaY = arenaLast.y;

        // the final guards, at the far end of the last platform, right before the exit gate
        Boss(arenaRight - 11.0f, arenaY, arenaLeft + 3.0f, arenaRight - 3.0f);
        Witch(arenaRight - 6.5f, arenaY, arenaRight - 22.0f, arenaRight - 1.5f);
        Witch(arenaRight - 16.0f, arenaY, arenaRight - 22.0f, arenaRight - 1.5f);

        float gateX = arenaRight - 3.5f;
        Gate(gateX, arenaY);

        Decor(37, arenaLeft + 1.4f, arenaY, 3.0f);
        Decor(37, arenaRight - 8.0f, arenaY, 3.0f, true);
        Decor(17, arenaLeft + 6.0f, arenaY, 3.0f);
        Decor(17, arenaRight - 14.0f, arenaY, 3.0f);
        for (int i = 0; i < 5; i++)
            Decor(71, arenaLeft + 4.0f + i * 8.5f, arenaY, 2.4f, i % 2 == 1, 0.04f);
        Decor(25, arenaLeft + 14.0f, arenaY, 2.6f);
        Decor(46, arenaRight - 18.0f, arenaY, 2.4f);

        // ---------------------------------------------------------
        // FINISHING TOUCHES
        // ---------------------------------------------------------

        DecorateBigPlatforms();
        BuildSky();
        BuildWallsAndBounds(start, gateX);
        PlacePlayerAndCamera(start);
        SetMusic();

        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene);

        log.AppendLine("platforms: " + platformCount + " | level spans x " + minX.ToString("0") + " .. " + maxX.ToString("0") + ", y " + minY.ToString("0") + " .. " + maxY.ToString("0") + " | arena x " + arenaLeft.ToString("0") + " .. " + arenaRight.ToString("0") + " | gate x " + gateX.ToString("0.0"));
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

            if (s != null && s.name.StartsWith("Ice_"))
                sprites[int.Parse(s.name.Substring(4))] = s;
        }

        byte[] bytes = System.IO.File.ReadAllBytes(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", SheetPath)));
        Texture2D t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        ImageConversion.LoadImage(t, bytes);
        pixels = t.GetPixels32();
        sheetWidth = t.width;
        Object.DestroyImmediate(t);

        surfaces = new Dictionary<int, Surface>();
    }

    // Finds the ice you actually stand on.
    //   1. the body of the piece: the first row from the top that is at least 55% as wide as the piece
    //   2. the walking level: the HIGHEST height shared by at least a quarter of the body's columns.
    //      (Crystal tips and spikes are narrow and all different heights, so they are ignored; a
    //       pedestal's flat cap is wide, so it is found.)
    //   3. the walkable columns: those whose top is at (or above) that level, to the left and right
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

        // 1. the body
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

        // 2. the walking level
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

        // 3. the walkable columns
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

    // keep decorations away from things the player has to read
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

    // Puts a platform with its walkable top centred on surfaceCenterX at height surfaceY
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

        // a solid strip whose top edge is exactly the ice you stand on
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

        if (width >= 6f && !name.StartsWith("Ice Lift") && !name.StartsWith("Ice Ferry"))
            bigPlatforms.Add(p);

        return p;
    }

    // The next platform: its walkable top starts "gap" units after the previous one ends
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
    // HAZARDS AND OBSTACLES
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

    private static void AddTrap(GameObject go, float damage)
    {
        TrapDamage trap = go.AddComponent<TrapDamage>();
        SetNumber(trap, "damage", damage);
        SetNumber(trap, "damageInterval", 0.6f);
    }

    // Ice spikes standing on a surface
    private static void Spikes(int idx, float centerX, float baseY, float scale, float damage)
    {
        Sprite sp = sprites[idx];
        float u = scale / 100f;
        float h = sp.rect.height, w = sp.rect.width;

        float centerY = baseY + (h * 0.5f - 3f) * u;
        GameObject go = SpriteObject(gHazards, "Spikes Ice_" + idx.ToString("00"), idx, new Vector2(centerX, centerY), scale, OrderSolid, false);

        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(w * 0.74f / 100f, h * 0.62f / 100f);
        box.offset = new Vector2(0f, -h * 0.04f / 100f);

        AddTrap(go, damage);
        Reserve(centerX, centerY, w * u, h * u);
        Track(centerX, baseY);
    }

    // A tall spiked bar (harmful all along its length)
    private static void SpikeBar(int idx, float centerX, float centerY, float scale, float damage)
    {
        Sprite sp = sprites[idx];
        float h = sp.rect.height, w = sp.rect.width;

        GameObject go = SpriteObject(gHazards, "Spike Bar Ice_" + idx.ToString("00"), idx, new Vector2(centerX, centerY), scale, OrderSolid, false);

        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(w * 0.7f / 100f, h * 0.92f / 100f);

        AddTrap(go, damage);
        Reserve(centerX, centerY, w / 100f * scale, h / 100f * scale);
        Track(centerX, centerY);
    }

    // A spinning spiked block
    private static void Blade(int idx, float centerX, float centerY, float scale, float damage)
    {
        Sprite sp = sprites[idx];

        GameObject go = SpriteObject(gHazards, "Spinning Blade", idx, new Vector2(centerX, centerY), scale, OrderSolid, false);

        CircleCollider2D circle = go.AddComponent<CircleCollider2D>();
        circle.isTrigger = true;
        circle.radius = Mathf.Min(sp.rect.width, sp.rect.height) * 0.42f / 100f;

        AddTrap(go, damage);

        Spinner spin = go.AddComponent<Spinner>();
        SetNumber(spin, "degreesPerSecond", 200f);

        Track(centerX, centerY);
    }

    // A solid block you have to jump over (like the crates in Level 9)
    private static void Crate(int idx, float centerX, float baseY, float scale)
    {
        Sprite sp = sprites[idx];
        float u = scale / 100f;
        float w = sp.rect.width, h = sp.rect.height;

        float centerY = baseY + (h * 0.5f - 2f) * u;
        GameObject go = SpriteObject(gHazards, "Ice Crate " + idx, idx, new Vector2(centerX, centerY), scale, OrderSolid, false);
        go.tag = "Ground";
        go.layer = LayerMask.NameToLayer("Ground");

        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.size = new Vector2((w - 10f) / 100f, (h - 8f) / 100f);
        box.offset = Vector2.zero;

        Reserve(centerX, centerY, w * u, h * u);
    }

    // A falling icicle: a floating chunk of ice "above" with an icicle hanging from it
    private static void IcicleTrap(float centerX, float groundY, float hangHeight, int anchorIdx, int icicleIdx)
    {
        Sprite anchor = sprites[anchorIdx];
        Sprite ice = sprites[icicleIdx];

        float anchorScale = 2.6f;
        float iceScale = 2.4f;

        float hangTop = groundY + hangHeight;

        float anchorHeight = anchor.rect.height / 100f * anchorScale;
        SpriteObject(gDecor, "Icicle Anchor", anchorIdx, new Vector2(centerX, hangTop + anchorHeight * 0.45f), anchorScale, OrderBackDecor, false);

        float iceHeight = ice.rect.height / 100f * iceScale;
        GameObject go = SpriteObject(gHazards, "Falling Icicle", icicleIdx, new Vector2(centerX, hangTop - iceHeight * 0.5f + 0.2f), iceScale, OrderSolid, false);

        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(ice.rect.width * 0.6f / 100f, ice.rect.height * 0.85f / 100f);

        go.AddComponent<FallingIcicle>();

        Track(centerX, hangTop + anchorHeight);
    }

    // =========================================================
    // DECORATION
    // =========================================================

    // Stands a decoration on a surface (always BEHIND the player and the enemies).
    // If something the player has to read is in the way it slides sideways, or is left out.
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

            GameObject go = SpriteObject(gDecor, "Decor Ice_" + idx.ToString("00"), idx, new Vector2(cx, baseY + (sp.rect.height * 0.5f - 3f) * u), scale, OrderBackDecor, flip);

            if (pulse > 0f)
            {
                FloatBob bob = go.AddComponent<FloatBob>();
                bob.amplitude = 0f;
                bob.pulse = pulse;
                bob.speed = 3.2f;
            }

            return;
        }

        log.AppendLine("  (decoration Ice_" + idx.ToString("00") + " near x=" + centerX.ToString("0") + " left out: no clear space)");
    }

    // Crystal shards and clusters growing behind the wide platforms (scenery only)
    private static void DecorateBigPlatforms()
    {
        int[] shards = { 19, 21, 24, 54 };
        System.Random rnd = new System.Random(77);

        for (int i = 0; i < bigPlatforms.Count; i++)
        {
            Plat p = bigPlatforms[i];

            Decor(shards[rnd.Next(shards.Length)], p.left + p.Width * 0.18f, p.y, 2.2f, rnd.Next(2) == 0);
            Decor(shards[rnd.Next(shards.Length)], p.right - p.Width * 0.15f, p.y, 2.0f, rnd.Next(2) == 0);

            if (i % 3 == 0)
                Decor(i % 2 == 0 ? 25 : 46, p.Center + p.Width * 0.2f, p.y, 2.2f);
        }
    }

    // A crystal floating in the air (looks, and shows where to jump)
    private static void Gem(int idx, float x, float y, float scale)
    {
        GameObject go = SpriteObject(gDecor, "Floating Gem " + idx, idx, new Vector2(x, y), scale, OrderBackDecor + 1, false);

        FloatBob bob = go.AddComponent<FloatBob>();
        bob.amplitude = 0.3f;
        bob.speed = 1.4f;
        bob.pulse = 0.04f;
    }

    // =========================================================
    // ENEMIES AND POTIONS
    // =========================================================

    private static GameObject SpawnEnemy(string path, Transform parent, string name, float x, float y, Vector3 scale, float maxHealth, float leashMin, float leashMax)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);

        if (prefab == null)
        {
            log.AppendLine("MISSING PREFAB " + path);
            return null;
        }

        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.name = name;
        go.transform.position = new Vector3(x, y, 0f);
        go.transform.localScale = scale;
        go.tag = "Enemy";
        go.layer = LayerMask.NameToLayer("Enemy");

        // enemies are drawn ABOVE the platforms (in the other levels too: platforms 0-1, enemies 2-3)
        // (an aura or shadow behind the body, order below 0, stays behind everything - as in Level 4)
        foreach (SpriteRenderer sr in go.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (sr.sortingOrder >= 0)
                sr.sortingOrder += OrderEnemyBoost;
        }

        if (go.GetComponent<EnemyHealthBar>() == null)
            go.AddComponent<EnemyHealthBar>();

        Component ai = go.GetComponent<FrostWolfAI>();
        if (ai == null) ai = go.GetComponent<FrostWitchAI>();
        if (ai == null) ai = go.GetComponent<FrostFangAI>();
        if (ai != null) SetNumber(ai, "maxHealth", maxHealth);

        // a safety net so it cannot walk off its own platform
        EnemyLeash leash = go.AddComponent<EnemyLeash>();
        leash.minX = leashMin;
        leash.maxX = leashMax;

        return go;
    }

    private static void Wolf(float x, float surfaceY, float leashMin, float leashMax)
    {
        SpawnEnemy(WolfPath, gEnemies, "Frost Wolf", x, surfaceY + 3.2f, new Vector3(0.73f, 0.73f, 1.83f), 120f, leashMin, leashMax);
        Reserve(x, surfaceY + 2.4f, 4.6f, 5.0f);
    }

    private static void Witch(float x, float surfaceY, float leashMin, float leashMax)
    {
        SpawnEnemy(WitchPath, gEnemies, "Frost Witch", x, surfaceY + 2.2f, new Vector3(0.94f, 0.65f, 1f), 100f, leashMin, leashMax);
        Reserve(x, surfaceY + 2.0f, 4.0f, 4.4f);
    }

    private static void Boss(float x, float surfaceY, float leashMin, float leashMax)
    {
        SpawnEnemy(FangPath, gBoss, "Frost Fang", x, surfaceY + 3.5f, Vector3.one, 500f, leashMin, leashMax);
        Reserve(x, surfaceY + 3.5f, 8f, 8f);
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
    // THE EXIT GATE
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
        Sprite frame = sprites[27];

        for (int i = exit.transform.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(exit.transform.GetChild(i).gameObject);

        float centerY = surfaceY + (frame.rect.height * 0.5f - 3f) / 100f * scale;
        exit.transform.position = new Vector3(x, centerY, 0f);
        exit.transform.localScale = new Vector3(scale, scale, 1f);

        SpriteRenderer sr = exit.GetComponent<SpriteRenderer>();
        sr.sprite = frame;
        sr.sortingOrder = OrderSolid;
        sr.flipX = false;

        BoxCollider2D box = exit.GetComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(0.95f, 1.5f);
        box.offset = new Vector2(0f, -0.1f);

        // on to Level 11
        FinishPoint fp = exit.GetComponent<FinishPoint>();
        SetNumber(fp, "goNextLevel", 1f);

        SerializedObject so = new SerializedObject(fp);
        so.FindProperty("levelName").stringValue = "Level 11";
        so.ApplyModifiedPropertiesWithoutUndo();

        // the glow inside the frame
        GameObject glow = new GameObject("Portal Glow");
        glow.transform.SetParent(exit.transform, false);
        glow.transform.localPosition = new Vector3(0f, -0.06f, 0f);
        glow.transform.localScale = new Vector3(1.45f, 2.0f, 1f);

        SpriteRenderer gsr = glow.AddComponent<SpriteRenderer>();
        gsr.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        gsr.color = new Color(0.45f, 0.92f, 1f, 0.6f);
        gsr.sortingOrder = OrderPlatform;

        FloatBob pulse = glow.AddComponent<FloatBob>();
        pulse.amplitude = 0f;
        pulse.pulse = 0.07f;
        pulse.speed = 2.2f;

        Reserve(x, centerY, 6.0f, 6.5f);

        Gem(58, x - 3.2f, surfaceY + 3.5f, 1.4f);
        Gem(59, x + 3.2f, surfaceY + 4.0f, 1.4f);
        Decor(71, x - 3.8f, surfaceY, 2.6f, false, 0.05f);
        Decor(71, x + 3.8f, surfaceY, 2.6f, true, 0.05f);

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

        // big enough to fill the screen from the lowest to the highest place the camera goes
        float scale = 5.0f;
        float tileWidth = sky.rect.width / 100f * scale;
        float centerX = (minX + maxX) * 0.5f;
        float centerY = 10f;

        // mirrored neighbours, so the crystal cliffs at the edges of the picture meet each other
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

        // The camera may roam over the whole level. Its view (16 units tall) always stays inside
        // the background, which covers y = -9 .. 29.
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
