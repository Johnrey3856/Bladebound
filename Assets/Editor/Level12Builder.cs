using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// =============================================================
// LEVEL 12 BUILDER  -  CYBER CITY   (platforms only: no enemies yet)
//
// Builds the whole level into the open "Level 12" scene:
//   Tools > Level 12 > Build Cyber City
//
// Built the way the other levels are: groups called Platform /
// Hazards / Decorations / Background / Walls / Bottle, platforms
// are a sprite + a BoxCollider2D on the Ground layer fitted to the
// metal you can SEE, and a static mirrored background.
//
// The platforms are the stars:
//   hover platforms, hard-light bridges that phase in and out,
//   conveyor belts, crumbling glitch tiles, moving ferries and lifts,
//   spring pads and a teleport pad.
//
// Every platform is placed by its measured walkable edge plus an
// exact gap, so the jumps are exactly as designed:
//   single jump : clears about 4.7 units across, climbs about 2.4
//   double jump : clears about 8 units across, climbs about 4.8
// Safe to run again: it removes what it built last time first.
// =============================================================

public static class Level12Builder
{
    private const string SheetPath = "Assets/Bladebound/Platform/CYBER CITY.png";
    private const string BackgroundPath = "Assets/Bladebound/Backgrounds/CYBER CITY backgroun.png";
    private const string MusicPath = "Assets/Bladebound/Audio/music/atlasaudio-adventure-518065.mp3";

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

    private static Transform gPlatforms, gHazards, gDecor, gSky, gWalls;
    private static Plat prev;
    private static int platformCount;
    private static float minX, maxX, minY, maxY;
    private static StringBuilder log;
    private static List<Rect> reserved;
    private static List<Plat> bigPlatforms;

    // =========================================================
    // ENTRY
    // =========================================================

    [MenuItem("Tools/Level 12/Build Cyber City")]
    public static void BuildMenu()
    {
        Debug.Log(Build());
    }

    public static string Build()
    {
        Scene scene = SceneManager.GetActiveScene();

        if (scene.name != "Level 12")
            return "Open the Level 12 scene first (the open scene is '" + scene.name + "').";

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
        gWalls = Group("Walls");

        // ===== 1. STREET LEVEL (warm-up) ===========================
        Plat start = Place(8, 0f, 0f, 3.4f, false, "Street Start");
        prev = start;

        Decor(66, start.left + 0.9f, start.y, 2.4f);
        Decor(65, start.Center + 0.5f, start.y, 2.6f);
        Decor(68, start.right - 0.8f, start.y, 2.4f, true);

        Plat a1 = Chain(18, 3.4f, 0.5f, 3.2f, false, "Boost Belt 1");        // carries you forward
        Conveyor(1, 4.5f);

        Plat a2 = Chain(10, 3.4f, 0.4f, 3.4f, false, "Street Block");
        Plat a3 = Chain(2, 3.4f, 0.4f, 3.4f, true, "Street Hub");
        Plat a4 = Chain(12, 3.4f, 0.0f, 3.4f, false, "Street Corner");
        Orb(27, a2.Center + 1.0f, a2.y + 3.4f, 1.3f);
        Orb(34, a3.Center, a3.y + 3.8f, 1.2f);

        // ===== 2. PHASE RUN (hard-light bridges in a wave) =========
        Plat r0 = Chain(17, 3.4f, 0.4f, 3.4f, false, "Phase Rest 1");
        Chain(64, 3.4f, 0.0f, 3.4f, false, "Phase Bridge 1");   Phasing(0.00f, 2.4f, 1.6f);
        Chain(64, 3.4f, 0.0f, 3.4f, false, "Phase Bridge 2");   Phasing(0.17f, 2.4f, 1.6f);
        Chain(64, 3.4f, 0.0f, 3.4f, false, "Phase Bridge 3");   Phasing(0.34f, 2.4f, 1.6f);
        Plat r1 = Chain(49, 3.4f, 0.2f, 3.4f, false, "Phase Rest 2");
        Chain(64, 3.4f, 0.2f, 3.4f, false, "Phase Bridge 4");   Phasing(0.00f, 2.4f, 1.6f);
        Chain(64, 3.4f, 0.2f, 3.4f, false, "Phase Bridge 5");   Phasing(0.17f, 2.4f, 1.6f);
        Chain(64, 3.4f, 0.2f, 3.4f, false, "Phase Bridge 6");   Phasing(0.34f, 2.4f, 1.6f);
        Chain(64, 3.4f, 0.2f, 3.4f, false, "Phase Bridge 7");   Phasing(0.51f, 2.4f, 1.6f);
        Plat r2 = Chain(62, 3.4f, 0.2f, 3.4f, false, "Phase Rest 3");
        Decor(73, r0.left + 0.6f, r0.y, 2.6f);
        Decor(69, r1.Center, r1.y, 2.6f);
        Decor(67, r2.right - 1.0f, r2.y, 2.4f, true);

        // ===== 3. ELEVATOR SHAFT (spring + lift) ===================
        Plat s1 = Chain(62, 3.4f, 0.2f, 3.4f, false, "Shaft Base");
        Spring(s1.Center, s1.y, 2.4f);
        Plat s2 = Chain(9, 6.0f, 5.0f, 3.4f, false, "Shaft Ledge");
        Decor(16, s1.left + 0.4f, s1.y, 2.2f);
        Decor(13, s2.left + 0.5f, s2.y, 2.2f);

        Plat liftStart = Place(49, s2.right + 3.0f + 2.1f, s2.y, 3.4f, false, "Cyber Lift");
        AddMoving(liftStart, new Vector2(0f, 5.0f), 2.6f, 0.9f, 0f);
        float liftTopY = s2.y + 5.0f;
        prev = new Plat { left = liftStart.left, right = liftStart.right, y = liftTopY };

        Plat deck = Chain(8, 3.4f, 0.4f, 3.4f, false, "Skyline Deck");
        Decor(66, deck.left + 0.8f, deck.y, 2.4f);
        Decor(65, deck.right - 1.0f, deck.y, 2.6f, true);

        // ===== 4. ROOFTOP RUN (belts that push against you) ========
        Chain(18, 3.4f, -0.5f, 3.2f, true, "Reverse Belt 1");     Conveyor(-1, 4.0f);
        Chain(63, 3.4f, 0.0f, 3.4f, false, "Glitch Tile 1", true);
        Chain(21, 3.4f, 0.0f, 3.4f, false, "Glitch Tile 2", true);
        Chain(18, 3.4f, 0.0f, 3.2f, true, "Reverse Belt 2");      Conveyor(-1, 4.5f);
        Plat roof = Chain(10, 3.4f, 0.4f, 3.4f, false, "Rooftop");
        Chain(18, 3.4f, 0.0f, 3.2f, false, "Boost Belt 2");       Conveyor(1, 6.0f);
        Plat roof2 = Chain(2, 3.4f, 0.4f, 3.4f, false, "Rooftop Hub");
        Orb(33, roof.Center, roof.y + 3.6f, 1.2f);
        Decor(70, roof.left + 0.8f, roof.y, 2.4f);
        Decor(58, roof2.right - 0.8f, roof2.y, 2.2f);

        // ===== 5. TELEPORT GAP =====================================
        Plat t1 = Chain(12, 3.6f, 0.0f, 3.4f, false, "Teleport Deck (a)");
        Plat t2 = Chain(12, 28.0f, 0.0f, 3.4f, true, "Teleport Deck (b)");

        Transform padExit = TeleportPad(t2.left + 1.8f, t2.y, 2.6f, false, null, "Teleport Exit");
        TeleportPad(t1.right - 1.8f, t1.y, 2.6f, true, padExit, "Teleport Entrance");

        Orb(27, t1.right + 6.0f, t1.y + 4.0f, 1.6f);
        Orb(34, t1.right + 14.0f, t1.y + 7.0f, 1.8f);
        Orb(33, t1.right + 22.0f, t1.y + 4.5f, 1.6f);
        Decor(66, t1.left + 0.8f, t1.y, 2.4f);
        Decor(68, t2.right - 0.8f, t2.y, 2.4f, true);

        // ===== 6. SKYWAY (hover ferries) ===========================
        Plat k1 = Chain(4, 3.4f, 0.4f, 3.4f, false, "Skyway Dock 1");

        Plat ferryA = Place(49, k1.right + 3.0f + 2.1f, k1.y, 3.4f, false, "Hover Ferry A");
        AddMoving(ferryA, new Vector2(11.0f, 0f), 3.2f, 0.7f, 0f);
        prev = new Plat { left = ferryA.left + 11.0f, right = ferryA.right + 11.0f, y = k1.y };

        Plat k2 = Chain(4, 3.0f, 0.0f, 3.4f, false, "Skyway Dock 2");

        Plat ferryB = Place(62, k2.right + 3.0f + 2.2f, k2.y, 3.4f, false, "Hover Ferry B");
        AddMoving(ferryB, new Vector2(14.0f, 0f), 4.2f, 0.6f, 0f);
        prev = new Plat { left = ferryB.left + 14.0f, right = ferryB.right + 14.0f, y = k2.y };

        Plat k3 = Chain(4, 3.0f, 0.0f, 3.4f, false, "Skyway Dock 3");

        Plat ferryC = Place(49, k3.right + 3.0f + 2.1f, k3.y, 3.4f, false, "Hover Ferry C (rising)");
        AddMoving(ferryC, new Vector2(9.0f, 3.5f), 3.0f, 0.8f, 0f);
        prev = new Plat { left = ferryC.left + 9.0f, right = ferryC.right + 9.0f, y = k3.y + 3.5f };

        Plat k4 = Chain(17, 3.0f, 0.0f, 3.4f, false, "Skyway Dock 4");
        Orb(34, k1.Center, k1.y + 3.6f, 1.3f);
        Orb(27, k3.Center, k3.y + 3.6f, 1.3f);
        Decor(69, k4.right - 0.8f, k4.y, 2.6f);

        // a staircase of saucers back down toward the city
        Plat sc1 = Chain(21, 3.4f, -2.2f, 3.4f, false, "Saucer Step 1");
        Plat sc2 = Chain(21, 3.4f, -2.2f, 3.4f, true, "Saucer Step 2");
        Plat sc3 = Chain(21, 3.4f, -2.2f, 3.4f, false, "Saucer Step 3");

        // ===== 7. NEON FINALE ======================================
        Plat n0 = Chain(2, 3.6f, -1.2f, 3.4f, true, "Finale Deck 1");
        Chain(64, 3.6f, 0.0f, 3.4f, false, "Finale Bridge 1");   Phasing(0.00f, 2.0f, 1.6f);
        Chain(64, 3.6f, 0.0f, 3.4f, false, "Finale Bridge 2");   Phasing(0.15f, 2.0f, 1.6f);
        Chain(64, 3.6f, 0.0f, 3.4f, false, "Finale Bridge 3");   Phasing(0.30f, 2.0f, 1.6f);
        Chain(64, 3.6f, 0.0f, 3.4f, false, "Finale Bridge 4");   Phasing(0.45f, 2.0f, 1.6f);
        Plat n1 = Chain(10, 3.6f, 0.2f, 3.4f, false, "Finale Deck 2");
        Chain(63, 3.6f, 0.0f, 3.4f, false, "Finale Glitch 1", true);
        Chain(21, 3.6f, 0.0f, 3.4f, true, "Finale Glitch 2", true);
        Chain(63, 3.6f, 0.0f, 3.4f, false, "Finale Glitch 3", true);
        Plat n2 = Chain(18, 3.6f, 0.0f, 3.2f, true, "Finale Belt");     Conveyor(-1, 4.5f);

        Plat end1 = Chain(8, 3.6f, 0.0f, 3.8f, false, "Exit Deck (a)");
        Plat end2 = Chain(2, -0.2f, 0.0f, 3.6f, true, "Exit Deck (b)");

        float gateX = end2.right - 3.0f;
        Gate(gateX, end2.y);

        Decor(66, end1.left + 0.8f, end1.y, 2.6f);
        Decor(65, end1.Center, end1.y, 2.8f);
        Decor(68, end2.Center - 1.0f, end2.y, 2.6f);
        Decor(65, end2.right - 0.4f, end2.y, 2.8f, true);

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

        log.AppendLine("platforms: " + platformCount + " | level spans x " + minX.ToString("0") + " .. " + maxX.ToString("0") + ", y " + minY.ToString("0") + " .. " + maxY.ToString("0") + " | exit door x " + gateX.ToString("0.0"));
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

            if (s != null && s.name.StartsWith("Cyber_"))
                sprites[int.Parse(s.name.Substring(6))] = s;
        }

        byte[] bytes = System.IO.File.ReadAllBytes(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", SheetPath)));
        Texture2D t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        ImageConversion.LoadImage(t, bytes);
        pixels = t.GetPixels32();
        sheetWidth = t.width;
        Object.DestroyImmediate(t);

        surfaces = new Dictionary<int, Surface>();
    }

    // The metal you actually stand on: the height shared by the MOST columns of the piece, and
    // the longest unbroken stretch at that height. Antennas, thrusters and spikes are narrow and ignored.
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

        if (width >= 6f && !name.Contains("Ferry") && !name.Contains("Lift"))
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
        MovingIcePlatform m = LastPlatform().AddComponent<MovingIcePlatform>();
        m.travel = travel;
        m.speed = speed;
        m.pauseAtEnds = pause;
        m.startDelay = delay;

        Track(p.left + travel.x, p.y + travel.y);
        Track(p.right + travel.x, p.y + travel.y);

        return m;
    }

    // a hard-light bridge: fades in and out on a rhythm
    private static void Phasing(float phase, float onTime, float offTime)
    {
        PhasingPlatform ph = LastPlatform().AddComponent<PhasingPlatform>();
        ph.phase = phase;
        ph.onTime = onTime;
        ph.offTime = offTime;
    }

    // a belt that carries you (1 = right, -1 = left)
    private static void Conveyor(int direction, float speed)
    {
        ConveyorPlatform c = LastPlatform().AddComponent<ConveyorPlatform>();
        c.direction = direction;
        c.speed = speed;
    }

    // =========================================================
    // PADS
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

    // The spring pad: launches you upward
    private static void Spring(float centerX, float baseY, float scale)
    {
        Sprite sp = sprites[51];
        float u = scale / 100f;
        float w = sp.rect.width, h = sp.rect.height;

        float centerY = baseY + (h * 0.5f - 2f) * u;
        GameObject go = SpriteObject(gHazards, "Bounce Pad", 51, new Vector2(centerX, centerY), scale, OrderSolid, false);

        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(w * 0.8f / 100f, h * 0.7f / 100f);
        box.offset = new Vector2(0f, h * 0.05f / 100f);

        go.AddComponent<BouncePad>();

        // a soft glow so it reads as a launcher
        GameObject glow = new GameObject("Pad Glow");
        glow.transform.SetParent(go.transform, false);
        glow.transform.localPosition = new Vector3(0f, 0.15f, 0f);
        glow.transform.localScale = new Vector3(1.4f, 0.5f, 1f);

        SpriteRenderer gsr = glow.AddComponent<SpriteRenderer>();
        gsr.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        gsr.color = new Color(0.9f, 0.4f, 1f, 0.45f);
        gsr.sortingOrder = OrderPlatform;

        FloatBob pulse = glow.AddComponent<FloatBob>();
        pulse.amplitude = 0f;
        pulse.pulse = 0.12f;
        pulse.speed = 3.0f;

        Reserve(centerX, centerY, w * u + 1f, h * u);
    }

    // A teleport pad. The entrance carries you to the exit.
    private static Transform TeleportPad(float centerX, float baseY, float scale, bool teleports, Transform destination, string name)
    {
        Sprite sp = sprites[14];
        float u = scale / 100f;
        float w = sp.rect.width, h = sp.rect.height;

        float centerY = baseY + (h * 0.5f - 2f) * u;
        GameObject go = SpriteObject(gHazards, name, 14, new Vector2(centerX, centerY), scale, OrderSolid, false);

        if (teleports)
        {
            BoxCollider2D box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(w * 0.7f / 100f, h * 1.3f / 100f);
            box.offset = new Vector2(0f, h * 0.35f / 100f);

            Teleporter t = go.AddComponent<Teleporter>();
            t.destination = destination;
            t.arrivalOffset = new Vector2(0f, 1.3f);
        }

        // a column of light above the pad
        GameObject beam = new GameObject("Pad Beam");
        beam.transform.SetParent(go.transform, false);
        beam.transform.localPosition = new Vector3(0f, 1.1f, 0f);
        beam.transform.localScale = new Vector3(1.3f, 3.2f, 1f);

        SpriteRenderer bsr = beam.AddComponent<SpriteRenderer>();
        bsr.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        bsr.color = new Color(0.3f, 0.85f, 1f, 0.4f);
        bsr.sortingOrder = OrderBackDecor + 2;

        FloatBob pulse = beam.AddComponent<FloatBob>();
        pulse.amplitude = 0f;
        pulse.pulse = 0.1f;
        pulse.speed = 2.6f;

        Reserve(centerX, centerY + 1.5f, w * u + 1f, 4f);

        return go.transform;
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

            GameObject go = SpriteObject(gDecor, "Decor Cyber_" + idx.ToString("00"), idx, new Vector2(cx, baseY + (sp.rect.height * 0.5f - 3f) * u), scale, OrderBackDecor, flip);

            if (pulse > 0f)
            {
                FloatBob bob = go.AddComponent<FloatBob>();
                bob.amplitude = 0f;
                bob.pulse = pulse;
                bob.speed = 3.2f;
            }

            return;
        }

        log.AppendLine("  (decoration Cyber_" + idx.ToString("00") + " near x=" + centerX.ToString("0") + " left out: no clear space)");
    }

    // a glowing orb drifting in the air (scenery, and it shows where to jump)
    private static void Orb(int idx, float x, float y, float scale)
    {
        GameObject go = SpriteObject(gDecor, "Floating Orb", idx, new Vector2(x, y), scale, OrderBackDecor + 1, false);

        FloatBob bob = go.AddComponent<FloatBob>();
        bob.amplitude = 0.3f;
        bob.speed = 1.4f;
        bob.pulse = 0.05f;
    }

    // lamps, banners, terminals and pylons along the wide platforms (scenery only)
    private static void DecorateBigPlatforms()
    {
        int[] pieces = { 66, 68, 65, 73, 69, 74, 13, 22, 58 };
        System.Random rnd = new System.Random(1212);

        for (int i = 0; i < bigPlatforms.Count; i++)
        {
            Plat p = bigPlatforms[i];

            Decor(pieces[rnd.Next(pieces.Length)], p.left + p.Width * 0.14f, p.y, 2.4f, rnd.Next(2) == 0);
            Decor(pieces[rnd.Next(pieces.Length)], p.right - p.Width * 0.12f, p.y, 2.4f, rnd.Next(2) == 0);
        }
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
        Sprite door = sprites[72];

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
        box.size = new Vector2(1.1f, 0.9f);
        box.offset = new Vector2(0f, -0.05f);

        // the last level so far: back to the main menu
        FinishPoint fp = exit.GetComponent<FinishPoint>();
        SetNumber(fp, "goNextLevel", 0f);

        SerializedObject so = new SerializedObject(fp);
        so.FindProperty("levelName").stringValue = "Starting menu";
        so.ApplyModifiedPropertiesWithoutUndo();

        GameObject glow = new GameObject("Door Glow");
        glow.transform.SetParent(exit.transform, false);
        glow.transform.localPosition = new Vector3(0f, -0.05f, 0f);
        glow.transform.localScale = new Vector3(1.0f, 0.85f, 1f);

        SpriteRenderer gsr = glow.AddComponent<SpriteRenderer>();
        gsr.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        gsr.color = new Color(0.55f, 0.4f, 1f, 0.45f);
        gsr.sortingOrder = OrderPlatform;

        FloatBob pulse = glow.AddComponent<FloatBob>();
        pulse.amplitude = 0f;
        pulse.pulse = 0.07f;
        pulse.speed = 2.2f;

        Reserve(x, centerY, 6.5f, 4.5f);

        Orb(27, x - 3.8f, surfaceY + 3.6f, 1.3f);
        Orb(34, x + 3.8f, surfaceY + 4.1f, 1.3f);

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

        // mirrored neighbours, so the towers at the edges of the picture meet each other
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
