using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// =============================================================
// LEVEL 6 BUILDER  -  MYSTIC SWAMP  (additions only)
//
//   Tools > Level 6 > Add Swamp Improvements
//
// This does NOT touch the platforms that are already in Level 6.
// It only ADDS, each in its own group, and removes only those groups
// when it is run again:
//
//   Swamp Improvements / Safety Pads    bobbing lily pads under the big gaps,
//                                       so a missed jump lands on a pad
//                                       instead of sending you back to the start
//   Swamp Improvements / Swamp Decor    green torches, toxic waterfalls and rune
//                                       boulders (the sheet's unused pieces)
//   Swamp Improvements / Platform Glow  a soft green glow under every platform
//   Swamp Improvements / Fireflies      drifting fireflies
//   Swamp Potions                       health potions after each dangerous stretch
//   Enemies                             the Toxic Toads
// =============================================================

public static class Level6Builder
{
    private const string SheetPath = "Assets/Bladebound/Platform/Mystic swamp.png";
    private const string ToadPath = "Assets/Bladebound/Enemies/ToxicToad/ToxicToad.prefab";
    private const string PotionPath = "Assets/Bladebound/Prefabs/HealthPotion.prefab";

    private static Dictionary<int, Sprite> sprites;
    private static Dictionary<int, Surface> surfaces;
    private static Color32[] pixels;
    private static int sheetWidth;

    private struct Surface
    {
        public int w, h, row, left, right;
    }

    private static Transform gRoot, gPads, gDecor, gGlow, gFireflies, gPotions, gEnemies;
    private static List<Rect> blocked;       // existing solid pieces and traps (nothing is put on top of them)
    private static List<Rect> solids;        // existing walkable platforms (x, top, width, thickness)
    private static StringBuilder log;
    private static Sprite glowSprite;

    [MenuItem("Tools/Level 6/Add Swamp Improvements")]
    public static void BuildMenu()
    {
        Debug.Log(Build());
    }

    public static string Build()
    {
        Scene scene = SceneManager.GetActiveScene();

        if (scene.name != "Level 6")
            return "Open the Level 6 scene first (the open scene is '" + scene.name + "').";

        // SAFETY: the Enemies group may now hold monsters you placed or moved yourself (and the Strangler).
        // Rebuilding would delete it, so this tool stops instead of overwriting your work.
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == "Enemies")
                return "Level 6 already has an 'Enemies' group (monsters you may have placed or moved). Nothing was changed. "
                     + "To rebuild the improvements anyway, delete the Enemies group yourself first.";
        }

        log = new StringBuilder();
        LoadAssets();
        glowSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

        int platformsBefore = CountPlatformPieces(scene);
        List<string> originalNames = OriginalPieceNames(scene);

        RemoveOldAdditions(scene);
        ScanExistingLevel(scene);

        gRoot = Group("Swamp Improvements", null);
        gPads = Group("Safety Pads", gRoot);
        gDecor = Group("Swamp Decor", gRoot);
        gGlow = Group("Platform Glow", gRoot);
        gFireflies = Group("Fireflies", gRoot);
        gPotions = Group("Swamp Potions", null);
        gEnemies = Group("Enemies", null);

        // ===== 1. SAFETY PADS: under the big gaps (a fall sends you back to the start) =====
        SafetyPad(4.95f, -5.7f, "gap: start island -> small island");
        SafetyPad(14.3f, -4.1f, "gap: small island -> first platform");
        SafetyPad(43.7f, -1.8f, "gap: lily pad 1 -> 2");
        SafetyPad(53.75f, -1.8f, "gap: lily pad 2 -> 3");
        SafetyPad(63.5f, -1.8f, "gap: lily pad 3 -> 4");
        SafetyPad(198.2f, 1.2f, "gap: climb islands -> upper platform");
        SafetyPad(257.1f, 1.5f, "gap: last platform -> exit totem");

        // ===== 2. SWAMP DECOR =====
        // torches light the way along the long walkways
        foreach (float x in new float[] { -3.2f, 18.2f, 74.5f, 91.5f, 109.5f, 119.5f, 126.5f, 141f, 155f, 169f, 183.5f, 201.5f, 236f, 249f })
            Torch(x);

        // toxic waterfalls and rune boulders behind the swamp floor and the top
        foreach (float x in new float[] { 126f, 144f, 159f, 176f, 70f, 241f })
            Scenery(7, x, 2.1f, 0.55f);

        foreach (float x in new float[] { 120.5f, 151f, 172.5f, 196f, 243f, 84f })
            Scenery(13, x, 0.85f, 0.45f);

        // ===== 3. PLATFORM GLOW + FIREFLIES =====
        PlatformGlow();
        Fireflies();

        // ===== 4. POTIONS =====
        Potion(20.5f);
        Potion(108.2f);
        Potion(150.5f);
        Potion(178.5f);
        Potion(203.8f);
        Potion(236.5f);
        Potion(250.2f);

        // ===== 5. THE TOXIC TOADS =====
        Toad(94f, 76f, 108f);
        Toad(141f, 127f, 157f);
        Toad(172f, 160f, 188f);
        Toad(243f, 235f, 252f);

        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene);

        int platformsAfter = CountPlatformPieces(scene);
        log.AppendLine("the original platform group: " + platformsBefore + " pieces before, " + platformsAfter + " after" + (platformsBefore == platformsAfter ? " (untouched)" : "  !!! CHANGED"));
        log.AppendLine(saved ? "scene saved" : "SAVE FAILED");
        log.AppendLine(CheckSavedFile(scene, originalNames));

        return log.ToString();
    }

    private static List<string> OriginalPieceNames(Scene scene)
    {
        List<string> names = new List<string>();

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name != "Platform")
                continue;

            foreach (Transform child in root.transform)
                names.Add(child.name);
        }

        return names;
    }

    // Reads the scene file that was just written and makes sure every original platform piece is in it.
    private static string CheckSavedFile(Scene scene, List<string> originalNames)
    {
        string path = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", scene.path));
        string text = System.IO.File.ReadAllText(path);

        Dictionary<string, int> wanted = new Dictionary<string, int>();

        foreach (string n in originalNames)
            wanted[n] = wanted.ContainsKey(n) ? wanted[n] + 1 : 1;

        int missing = 0;

        foreach (KeyValuePair<string, int> kv in wanted)
        {
            int found = 0, i = 0;
            string key = "m_Name: " + kv.Key + "\n";
            string flat = text.Replace("\r\n", "\n");

            while ((i = flat.IndexOf(key, i, System.StringComparison.Ordinal)) >= 0)
            {
                found++;
                i += key.Length;
            }

            if (found < kv.Value)
            {
                missing += kv.Value - found;
                Debug.LogError("Level 6 saved file is MISSING platform piece '" + kv.Key + "' (x" + (kv.Value - found) + ")");
            }
        }

        return missing == 0
            ? "FILE CHECK: all " + originalNames.Count + " original platform pieces are in the saved file"
            : "FILE CHECK FAILED: " + missing + " original platform pieces are missing from the saved file (see the Console)";
    }

    private static int CountPlatformPieces(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == "Platform")
                return root.transform.childCount;
        }

        return -1;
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

    // The part you actually stand on: the height shared by the MOST columns of the piece.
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

    private static Transform Group(string name, Transform parent)
    {
        GameObject g = new GameObject(name);

        if (parent != null)
            g.transform.SetParent(parent, false);

        return g.transform;
    }

    // remove only what this tool added last time (never the original platforms)
    private static void RemoveOldAdditions(Scene scene)
    {
        string[] names = { "Swamp Improvements", "Swamp Potions", "Enemies" };
        int removed = 0;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (System.Array.IndexOf(names, root.name) >= 0)
            {
                Object.DestroyImmediate(root);
                removed++;
            }
        }

        log.AppendLine("removed " + removed + " groups from an earlier run");
    }

    // remember where the existing platforms and traps are, so nothing is placed on top of them
    private static void ScanExistingLevel(Scene scene)
    {
        blocked = new List<Rect>();
        solids = new List<Rect>();

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name != "Platform")
                continue;

            foreach (Collider2D c in root.GetComponentsInChildren<Collider2D>())
            {
                Bounds b = c.bounds;
                Rect r = new Rect(b.min.x, b.min.y, b.size.x, b.size.y);

                blocked.Add(r);

                bool isTrap = c.isTrigger || c.GetComponent<TrapDamage>() != null;

                // a walkable platform: a thin solid piece
                if (!isTrap && b.size.y < 1.5f)
                    solids.Add(r);
            }
        }

        log.AppendLine("found " + solids.Count + " walkable platforms and " + blocked.Count + " colliders in the original level");
    }

    private static bool IsClear(Rect r)
    {
        foreach (Rect q in blocked)
        {
            if (q.Overlaps(r))
                return false;
        }

        return true;
    }

    // the walkable platform under a given x (the highest one at or below the given height)
    private static bool SurfaceAt(float x, float maxY, out float top)
    {
        top = float.MinValue;
        bool found = false;

        foreach (Rect r in solids)
        {
            if (x >= r.xMin + 0.2f && x <= r.xMax - 0.2f && r.yMax <= maxY + 0.05f && r.yMax > top)
            {
                top = r.yMax;
                found = true;
            }
        }

        return found;
    }

    // =========================================================
    // SAFETY PADS
    // =========================================================

    private static void SafetyPad(float centerX, float surfaceY, string why)
    {
        const int idx = 6;          // the lily pad piece, as in the level
        const float scale = 1.3f;   // the size of the level's own lily pads

        Surface s = Measure(idx);
        float u = scale / 100f;

        float surfaceCenterPx = (s.left + s.right) * 0.5f;
        float cx = centerX - (surfaceCenterPx - s.w * 0.5f) * u;
        float cy = surfaceY - ((s.row + 1) - s.h * 0.5f) * u;

        float width = (s.right - s.left + 1) * u;
        Rect padRect = new Rect(centerX - width * 0.5f - 0.3f, surfaceY - 0.9f, width + 0.6f, 2.8f);

        // nudge down if it would overlap an existing piece
        int tries = 0;

        while (!IsClear(padRect) && tries < 4)
        {
            surfaceY -= 0.6f;
            cy -= 0.6f;
            padRect.y -= 0.6f;
            tries++;
        }

        GameObject go = new GameObject("Safety Lily Pad");
        go.transform.SetParent(gPads, false);
        go.transform.position = new Vector3(cx, cy, 0f);
        go.transform.localScale = new Vector3(scale, scale, 1f);
        go.tag = "Ground";
        go.layer = LayerMask.NameToLayer("Ground");

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprites[idx];
        sr.sortingOrder = 1;

        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        float thickness = 0.8f / scale;
        box.size = new Vector2((s.right - s.left + 1) / 100f, thickness);
        box.offset = new Vector2((surfaceCenterPx - s.w * 0.5f) / 100f, ((s.row + 1) - s.h * 0.5f) / 100f - thickness * 0.5f);

        // it bobs: it sinks a little while you stand on it, and floats back up
        SinkingPlatform sink = go.AddComponent<SinkingPlatform>();
        sink.sinkDepth = 0.9f;
        sink.sinkSpeed = 0.55f;
        sink.riseSpeed = 1.6f;
        sink.riseDelay = 0.4f;

        log.AppendLine("  safety pad at x " + centerX.ToString("0.0") + ", top y " + surfaceY.ToString("0.0") + "  (" + why + ")" + (tries > 0 ? " [moved down to clear an obstacle]" : ""));
    }

    // =========================================================
    // DECORATION
    // =========================================================

    private static GameObject SpriteObject(Transform parent, string name, int idx, Vector2 center, float scale, int order, float z, bool flip)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(center.x, center.y, z);
        go.transform.localScale = new Vector3(scale, scale, 1f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprites[idx];
        sr.sortingOrder = order;
        sr.flipX = flip;

        return go;
    }

    // a green torch standing on the platform under x, with a flickering glow
    private static void Torch(float x)
    {
        float top;

        if (!SurfaceAt(x, 1000f, out top))
        {
            log.AppendLine("  (torch near x=" + x.ToString("0") + " left out: no platform there)");
            return;
        }

        // choose the highest platform under that x that is not a ceiling
        const float scale = 0.8f;
        Sprite sp = sprites[14];
        float u = scale / 100f;
        float w = sp.rect.width * u, h = sp.rect.height * u;

        Rect area = new Rect(x - w * 0.5f, top, w, h);

        if (!IsClear(area))
        {
            log.AppendLine("  (torch near x=" + x.ToString("0") + " left out: something is in the way)");
            return;
        }

        float centerY = top + (sp.rect.height * 0.5f - 3f) * u;
        GameObject go = SpriteObject(gDecor, "Swamp Torch", 14, new Vector2(x, centerY), scale, 0, -0.5f, false);

        // the flame's glow
        GameObject glow = new GameObject("Torch Glow");
        glow.transform.SetParent(go.transform, false);
        glow.transform.localPosition = new Vector3(0f, (sp.rect.height * 0.36f) / 100f, 0f);
        glow.transform.localScale = new Vector3(2.2f, 2.2f, 1f);

        SpriteRenderer gsr = glow.AddComponent<SpriteRenderer>();
        gsr.sprite = glowSprite;
        gsr.color = new Color(0.45f, 1f, 0.45f, 0.30f);
        gsr.sortingOrder = 0;

        FloatBob flicker = glow.AddComponent<FloatBob>();
        flicker.amplitude = 0f;
        flicker.pulse = 0.18f;
        flicker.speed = 5.5f;
    }

    // a waterfall or boulder standing on the platform under x, in the background
    private static void Scenery(int idx, float x, float scale, float alpha)
    {
        float top;

        if (!SurfaceAt(x, 1000f, out top))
        {
            log.AppendLine("  (scenery " + idx + " near x=" + x.ToString("0") + " left out: no platform there)");
            return;
        }

        Sprite sp = sprites[idx];
        float u = scale / 100f;
        float centerY = top + (sp.rect.height * 0.5f - 3f) * u;

        // behind the platforms (they are draw order 1), in front of the background picture
        GameObject go = SpriteObject(gDecor, idx == 7 ? "Toxic Waterfall" : "Rune Boulder", idx, new Vector2(x, centerY), scale, 0, -0.4f, false);
        Color c = go.GetComponent<SpriteRenderer>().color;
        c.a = Mathf.Clamp01(alpha + 0.4f);
        go.GetComponent<SpriteRenderer>().color = c;

        if (idx == 7)
        {
            // the waterfall shimmers
            FloatBob shimmer = go.AddComponent<FloatBob>();
            shimmer.amplitude = 0f;
            shimmer.pulse = 0.015f;
            shimmer.speed = 1.6f;
        }
    }

    // a soft green glow under every walkable platform
    private static void PlatformGlow()
    {
        int n = 0;

        foreach (Rect r in solids)
        {
            if (r.width < 2f)
                continue;

            GameObject glow = new GameObject("Platform Glow");
            glow.transform.SetParent(gGlow, false);
            glow.transform.position = new Vector3(r.center.x, r.yMax - 0.5f, -0.3f);
            glow.transform.localScale = new Vector3(r.width * 1.15f, 1.6f, 1f);

            SpriteRenderer sr = glow.AddComponent<SpriteRenderer>();
            sr.sprite = glowSprite;
            sr.color = new Color(0.4f, 1f, 0.55f, 0.20f);
            sr.sortingOrder = 0;

            FloatBob pulse = glow.AddComponent<FloatBob>();
            pulse.amplitude = 0f;
            pulse.pulse = 0.07f;
            pulse.speed = 1.2f + (n % 5) * 0.2f;

            n++;
        }

        log.AppendLine("platform glow under " + n + " platforms");
    }

    // drifting fireflies around the platforms
    private static void Fireflies()
    {
        System.Random rnd = new System.Random(6006);
        int n = 0;

        foreach (Rect r in solids)
        {
            int count = r.width > 6f ? 3 : 1;

            for (int i = 0; i < count; i++)
            {
                float x = r.xMin + (float)rnd.NextDouble() * r.width;
                float y = r.yMax + 1.2f + (float)rnd.NextDouble() * 3.4f;

                // never inside a trap or another piece
                if (!IsClear(new Rect(x - 0.3f, y - 0.3f, 0.6f, 0.6f)))
                    continue;

                GameObject fly = new GameObject("Firefly");
                fly.transform.SetParent(gFireflies, false);
                fly.transform.position = new Vector3(x, y, -0.8f);

                float size = 0.22f + (float)rnd.NextDouble() * 0.2f;
                fly.transform.localScale = new Vector3(size, size, 1f);

                SpriteRenderer sr = fly.AddComponent<SpriteRenderer>();
                sr.sprite = glowSprite;
                sr.color = new Color(0.85f, 1f, 0.45f, 0.75f);
                sr.sortingOrder = 0;

                FloatBob bob = fly.AddComponent<FloatBob>();
                bob.amplitude = 0.35f + (float)rnd.NextDouble() * 0.35f;
                bob.speed = 0.5f + (float)rnd.NextDouble() * 0.8f;
                bob.pulse = 0.35f;

                n++;
            }
        }

        log.AppendLine("fireflies: " + n);
    }

    // =========================================================
    // POTIONS AND TOADS
    // =========================================================

    private static void Potion(float x)
    {
        float top;

        if (!SurfaceAt(x, 1000f, out top))
        {
            log.AppendLine("  (potion near x=" + x.ToString("0") + " left out: no platform there)");
            return;
        }

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PotionPath);

        if (prefab == null)
        {
            log.AppendLine("MISSING PREFAB " + PotionPath);
            return;
        }

        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, gPotions);
        go.name = "Health Potion";
        go.transform.position = new Vector3(x, top + 1.1f, 0f);

        FloatBob bob = go.AddComponent<FloatBob>();
        bob.amplitude = 0.14f;
        bob.speed = 2.0f;

        log.AppendLine("  potion at x " + x.ToString("0.0") + ", y " + (top + 1.1f).ToString("0.0"));
    }

    // a Toxic Toad stands on its platform (the picture's pivot is at its feet)
    private static void Toad(float x, float leashMin, float leashMax)
    {
        float top;

        if (!SurfaceAt(x, 1000f, out top))
        {
            log.AppendLine("  (toad near x=" + x.ToString("0") + " left out: no platform there)");
            return;
        }

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ToadPath);

        if (prefab == null)
        {
            log.AppendLine("MISSING PREFAB " + ToadPath + " (run Tools > Toxic Toad > Build Assets)");
            return;
        }

        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, gEnemies);
        go.name = "Toxic Toad";
        go.transform.position = new Vector3(x, top + 0.05f, 0f);

        EnemyLeash leash = go.AddComponent<EnemyLeash>();
        leash.minX = leashMin;
        leash.maxX = leashMax;

        log.AppendLine("  Toxic Toad at x " + x.ToString("0.0") + ", y " + (top + 0.05f).ToString("0.0") + ", roams " + leashMin.ToString("0") + ".." + leashMax.ToString("0"));
    }
}
