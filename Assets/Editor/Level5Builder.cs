using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// =============================================================
// LEVEL 5 BUILDER  -  DESERT RUIN
//
//   Tools > Level 5 > Rebuild Desert Ruin
//
// Replaces the platforms of Level 5 with a new layout made from the
// "Desert  ruin" sheet, and places the Sand Wraiths.
//
// It KEEPS: the player and where he starts, the camera, the UI, the
// background, the sound, and the exit flag (with its settings: it goes
// on to the next level, and only opens when every enemy is dead).
//
// Built the way the other levels are: groups called Platform / Hazards /
// Decorations / Walls / Enemies / Bottle, every platform is a sprite + a
// BoxCollider2D on the Ground layer fitted to the stone you can SEE.
//
// Every platform is placed by its measured walkable edge plus an exact gap:
//   single jump : clears about 4.7 units across, climbs about 2.4
//   double jump : clears about 8 units across, climbs about 4.8
// Safe to run again: it removes what it built last time first.
// =============================================================

public static class Level5Builder
{
    private const string SheetPath = "Assets/Bladebound/Platform/Desert  ruin.png";
    private const string WraithPath = "Assets/Bladebound/Enemies/SandWraith/SandWraith.prefab";
    private const string BrutePath = "Assets/Bladebound/Enemies/ScarabBrute/ScarabBrute.prefab";
    private const string PotionPath = "Assets/Bladebound/Prefabs/HealthPotion.prefab";

    private const int OrderFarDecor = -4;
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

    private static Transform gPlatforms, gHazards, gDecor, gEnemies, gPotions, gWalls;
    private static Plat prev;
    private static int platformCount;
    private static float minX, maxX, minY, maxY;
    private static StringBuilder log;
    private static List<Rect> reserved;
    private static List<Plat> bigPlatforms;

    [MenuItem("Tools/Level 5/Rebuild Desert Ruin")]
    public static void BuildMenu()
    {
        Debug.Log(Build());
    }

    public static string Build()
    {
        Scene scene = SceneManager.GetActiveScene();

        if (scene.name != "Level 5")
            return "Open the Level 5 scene first (the open scene is '" + scene.name + "').";

        LoadAssets();

        log = new StringBuilder();
        reserved = new List<Rect>();
        bigPlatforms = new List<Plat>();
        platformCount = 0;
        minX = minY = float.MaxValue;
        maxX = maxY = float.MinValue;

        GameObject exit = TakeOutTheExit(scene);

        RemoveOldContent(scene);

        gDecor = Group("Decorations");
        gPlatforms = Group("Platform");
        gHazards = Group("Hazards");
        gPotions = Group("Bottle");
        gEnemies = Group("Enemies");
        gWalls = Group("Walls");

        // ===== 1. DUNE GATE (the start: the warrior stands at x = -1.6, feet at y = -2.1) =====
        Plat start = Place(0, 1.6f, -2.1f, 2.4f, false, "Dune Gate");
        prev = start;

        Decor(9, start.left + 0.9f, start.y, 1.7f);                 // the ruined arch
        Decor(14, start.right - 1.8f, start.y, 1.3f);               // palm tree and signs
        Decor(17, start.Center + 1.0f, start.y, 1.6f);              // totem
        Potion(start.Center + 2.6f, start.y);

        // ===== 2. RUIN STEPS ====================================
        Plat c1 = Chain(2, 3.4f, 0.6f, 2.4f, false, "Ruin Step 1");
        Plat c2 = Chain(1, 3.4f, 0.8f, 2.4f, true, "Ruin Step 2");
        Plat c3 = Chain(4, 3.4f, 0.4f, 2.4f, false, "Ruin Step 3");
        Decor(18, c1.Center, c1.y, 1.3f);

        // ===== 3. SPIKE RUN + the first Sand Wraith =============
        Plat d1 = Chain(0, 3.6f, 0.0f, 2.4f, false, "Spike Run (a)");
        Plat d2 = Chain(0, -0.2f, 0.0f, 2.4f, true, "Spike Run (b)");
        Spikes(6, d1.left + 3.6f, d1.y, 1.5f, 8f);
        Spikes(6, d2.Center + 0.6f, d2.y, 1.5f, 8f);
        Wraith(d2.left + 3.0f, d1.y + 3.6f, d1.left - 2f, d2.right + 2f);
        Brute(d2.right - 4.2f, d2.y, d1.left + 2.4f, d2.right - 2.4f);               // a Scarab Brute guards the long run
        Potion(d2.right - 1.4f, d2.y);
        Decor(8, d1.left + 0.6f, d1.y, 1.6f);
        Decor(17, d2.right - 0.8f, d2.y, 1.6f);

        // ===== 4. QUICKSAND (slabs that sink) over a spike pit ==
        Plat q1 = Chain(11, 3.6f, 0.0f, 2.6f, false, "Quicksand 1");   Sinking();
        Plat q2 = Chain(11, 3.4f, 0.2f, 2.6f, false, "Quicksand 2");   Sinking();
        Plat q3 = Chain(11, 3.4f, 0.2f, 2.6f, false, "Quicksand 3");   Sinking();
        Plat q4 = Chain(11, 3.4f, 0.2f, 2.6f, false, "Quicksand 4");   Sinking();
        Spikes(6, q1.Center, q1.y - 8.0f, 2.6f, 15f);
        Spikes(6, q3.Center, q3.y - 8.0f, 2.6f, 15f);

        // ===== 5. ROPE BRIDGE + the second Sand Wraith ==========
        Plat e1 = Chain(0, 3.6f, 0.4f, 2.4f, false, "Bridge Landing");
        Plat bridge = Chain(3, 3.4f, 0.0f, 2.6f, false, "Rope Bridge");
        Plat e2 = Chain(0, 3.4f, 0.0f, 2.4f, true, "Bridge End");
        Wraith(bridge.Center, bridge.y + 4.0f, bridge.left - 3f, bridge.right + 3f);
        Potion(e2.Center, e2.y);
        Decor(9, e1.left + 0.6f, e1.y, 1.7f);
        Decor(18, e2.right - 1.0f, e2.y, 1.3f);

        // ===== 6. RUIN CLIMB ====================================
        Plat k1 = Chain(2, 3.4f, 2.0f, 2.4f, false, "Ruin Climb 1");
        Plat k2 = Chain(1, 3.4f, 2.0f, 2.4f, true, "Ruin Climb 2");
        Plat k3 = Chain(4, 3.4f, 2.0f, 2.4f, false, "Crumbling Sandstone", true);
        Plat k4 = Chain(2, 3.4f, 1.8f, 2.4f, false, "Ruin Climb 4");
        Decor(8, k1.Center, k1.y, 1.4f);

        // a platform that glides across the gap
        Plat ferry = Place(4, k4.right + 3.0f + 2.4f, k4.y, 2.4f, false, "Sand Ferry");
        AddMoving(ferry, new Vector2(12.0f, 0f), 3.0f, 0.7f, 0f);
        prev = new Plat { left = ferry.left + 12.0f, right = ferry.right + 12.0f, y = k4.y };

        Plat top = Chain(0, 3.0f, 0.0f, 2.4f, false, "Ruin Top");
        Potion(top.Center, top.y);
        Decor(14, top.right - 1.8f, top.y, 1.3f);

        // ===== 7. WRAITH ARENA ==================================
        Plat a1 = Chain(0, 3.6f, -1.0f, 2.6f, false, "Arena (a)");
        Plat a2 = Chain(0, -0.2f, 0.0f, 2.6f, true, "Arena (b)");
        Plat a3 = Chain(0, -0.2f, 0.0f, 2.6f, false, "Arena (c)");

        Wraith(a1.Center + 2.0f, a1.y + 3.8f, a1.left - 2f, a3.right + 2f);
        Wraith(a3.Center - 1.0f, a3.y + 3.8f, a1.left - 2f, a3.right + 2f);
        Brute(a2.Center - 1.0f, a2.y, a1.left + 2.4f, a3.right - 2.4f);               // and one in the final arena
        Potion(a1.left + 1.8f, a1.y);
        Potion(a2.Center, a2.y);

        float flagX = a3.right - 2.2f;
        PlaceExit(exit, flagX, a3.y);

        Decor(9, a1.left + 1.0f, a1.y, 1.8f);
        Decor(9, a3.right - 0.6f, a3.y, 1.8f, true);
        Decor(8, a2.Center, a2.y, 1.5f);

        // ---------------------------------------------------------
        FarRocks();
        DecorateBigPlatforms();
        BuildWallsAndBounds(start, flagX);

        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene);

        log.AppendLine("platforms: " + platformCount + " | level spans x " + minX.ToString("0") + " .. " + maxX.ToString("0") + ", y " + minY.ToString("0") + " .. " + maxY.ToString("0") + " | exit flag x " + flagX.ToString("0.0"));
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

            if (s != null)
                sprites[int.Parse(s.name.Substring(s.name.LastIndexOf('_') + 1))] = s;
        }

        byte[] bytes = System.IO.File.ReadAllBytes(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", SheetPath)));
        Texture2D t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        ImageConversion.LoadImage(t, bytes);
        pixels = t.GetPixels32();
        sheetWidth = t.width;
        Object.DestroyImmediate(t);

        surfaces = new Dictionary<int, Surface>();
    }

    // The stone you actually stand on: the height shared by the MOST columns of the piece, and
    // the longest unbroken stretch at that height. Vines, rope rails and spikes are narrow and ignored.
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

    // the exit flag lives inside the old Platform group: take it out before the group is removed
    private static GameObject TakeOutTheExit(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            FinishPoint fp = root.GetComponentInChildren<FinishPoint>(true);

            if (fp != null)
            {
                GameObject flag = fp.gameObject;
                flag.transform.SetParent(null);
                return flag;
            }
        }

        log.AppendLine("no exit flag (FinishPoint) found!");
        return null;
    }

    private static void RemoveOldContent(Scene scene)
    {
        string[] names = { "Platform", "Hazards", "Decorations", "Walls", "Enemies", "Bottle" };
        int removed = 0;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (System.Array.IndexOf(names, root.name) >= 0 || root.name.StartsWith("Bottle"))
            {
                Object.DestroyImmediate(root);
                removed++;
            }
        }

        log.AppendLine("removed " + removed + " old groups (the old platforms, hazards and potion)");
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

    private static GameObject LastPlatform()
    {
        return gPlatforms.GetChild(gPlatforms.childCount - 1).gameObject;
    }

    private static Plat Place(int idx, float surfaceCenterX, float surfaceY, float scale, bool flip, string name, bool crumble = false)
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

        if (width >= 6f && !name.Contains("Ferry"))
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

    private static void AddMoving(Plat p, Vector2 travel, float speed, float pause, float delay)
    {
        MovingIcePlatform m = LastPlatform().AddComponent<MovingIcePlatform>();
        m.travel = travel;
        m.speed = speed;
        m.pauseAtEnds = pause;
        m.startDelay = delay;

        Track(p.left + travel.x, p.y + travel.y);
        Track(p.right + travel.x, p.y + travel.y);
    }

    // quicksand: sinks while you stand on it
    private static void Sinking()
    {
        LastPlatform().AddComponent<SinkingPlatform>();
    }

    // =========================================================
    // HAZARDS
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

    // A strip of stone spikes standing on a surface
    private static void Spikes(int idx, float centerX, float baseY, float scale, float damage)
    {
        Sprite sp = sprites[idx];
        float u = scale / 100f;
        float w = sp.rect.width, h = sp.rect.height;

        float centerY = baseY + (h * 0.5f - 3f) * u;
        GameObject go = SpriteObject(gHazards, "Spikes", idx, new Vector2(centerX, centerY), scale, OrderSolid, false);

        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(w * 0.8f / 100f, h * 0.6f / 100f);
        box.offset = new Vector2(0f, -h * 0.03f / 100f);

        TrapDamage trap = go.AddComponent<TrapDamage>();
        SetNumber(trap, "damage", damage);
        SetNumber(trap, "damageInterval", 0.6f);

        Reserve(centerX, centerY, w * u, h * u);
        Track(centerX, baseY);
    }

    // =========================================================
    // DECORATION
    // =========================================================

    private static void Decor(int idx, float centerX, float baseY, float scale, bool flip = false)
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

            SpriteObject(gDecor, "Decor " + idx, idx, new Vector2(cx, baseY + (sp.rect.height * 0.5f - 3f) * u), scale, OrderBackDecor, flip);
            return;
        }

        log.AppendLine("  (decoration " + idx + " near x=" + centerX.ToString("0") + " left out: no clear space)");
    }

    // distant desert rocks behind the level, for depth
    private static void FarRocks()
    {
        Sprite sp = sprites[16];
        float scale = 2.6f;
        float w = sp.rect.width / 100f * scale;

        for (float x = minX - 20f; x < maxX + 40f; x += w * 0.9f)
        {
            GameObject go = SpriteObject(gDecor, "Far Rocks", 16, new Vector2(x, minY - 3.5f), scale, OrderFarDecor, false);
            go.GetComponent<SpriteRenderer>().color = new Color(0.85f, 0.7f, 0.65f, 0.7f);
        }
    }

    private static void DecorateBigPlatforms()
    {
        int[] pieces = { 8, 17, 18, 14 };
        System.Random rnd = new System.Random(555);

        for (int i = 0; i < bigPlatforms.Count; i++)
        {
            Plat p = bigPlatforms[i];

            Decor(pieces[rnd.Next(pieces.Length)], p.left + p.Width * 0.12f, p.y, 1.4f, rnd.Next(2) == 0);

            if (i % 2 == 0)
                Decor(pieces[rnd.Next(pieces.Length)], p.right - p.Width * 0.1f, p.y, 1.4f, rnd.Next(2) == 0);
        }
    }

    // =========================================================
    // ENEMIES AND POTIONS
    // =========================================================

    // A Sand Wraith floats, so it is placed in the air above its platform.
    private static void Wraith(float x, float y, float leashMin, float leashMax)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(WraithPath);

        if (prefab == null)
        {
            log.AppendLine("MISSING PREFAB " + WraithPath + " (run Tools > Sand Wraith > Build Assets)");
            return;
        }

        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, gEnemies);
        go.name = "Sand Wraith";
        go.transform.position = new Vector3(x, y, 0f);

        EnemyLeash leash = go.AddComponent<EnemyLeash>();
        leash.minX = leashMin;
        leash.maxX = leashMax;

        Reserve(x, y, 3.5f, 3.5f);
    }

    // A Scarab Brute walks, so it stands on its platform (the picture's pivot is at its feet).
    private static void Brute(float x, float surfaceY, float leashMin, float leashMax)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BrutePath);

        if (prefab == null)
        {
            log.AppendLine("MISSING PREFAB " + BrutePath + " (run Tools > Scarab Brute > Build Assets)");
            return;
        }

        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, gEnemies);
        go.name = "Scarab Brute";
        go.transform.position = new Vector3(x, surfaceY + 0.05f, 0f);

        EnemyLeash leash = go.AddComponent<EnemyLeash>();
        leash.minX = leashMin;
        leash.maxX = leashMax;

        Reserve(x, surfaceY + 1.5f, 5.2f, 3.4f);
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
    // THE EXIT FLAG (kept as it was; only moved to the end)
    // =========================================================

    private static void PlaceExit(GameObject exit, float x, float surfaceY)
    {
        if (exit == null)
            return;

        exit.transform.SetParent(gPlatforms, false);

        Sprite flag = exit.GetComponent<SpriteRenderer>().sprite;
        float scale = exit.transform.localScale.x;

        float centerY = surfaceY + (flag.rect.height * 0.5f - 3f) / 100f * scale;
        exit.transform.position = new Vector3(x, centerY, 0f);
        exit.transform.localScale = new Vector3(scale, scale, 1f);

        Reserve(x, centerY, 4f, 4f);
        Track(x, surfaceY);
    }

    // =========================================================
    // WALLS AND CAMERA LIMITS
    // =========================================================

    private static void BuildWallsAndBounds(Plat start, float flagX)
    {
        float leftX = start.left - 9f;
        float rightX = flagX + 9f;

        foreach (float x in new float[] { leftX, rightX })
        {
            GameObject wall = new GameObject(x == leftX ? "LeftWall" : "RightWall");
            wall.transform.SetParent(gWalls, false);
            wall.transform.position = new Vector3(x, (minY + maxY) * 0.5f, 0f);

            BoxCollider2D box = wall.AddComponent<BoxCollider2D>();
            box.size = new Vector2(1f, 90f);
        }

        // the camera may roam over the new level (the height stays as you had it)
        Scene scene = SceneManager.GetActiveScene();

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name != "BOUNDMAN")
                continue;

            BoxCollider2D box = root.GetComponent<BoxCollider2D>();
            Bounds b = box.bounds;

            float x0 = leftX - 3f, x1 = rightX + 3f;

            root.transform.position = new Vector3((x0 + x1) * 0.5f, b.center.y, 0f);
            root.transform.localScale = Vector3.one;
            box.offset = Vector2.zero;
            box.size = new Vector2(x1 - x0, b.size.y);
        }
    }
}
