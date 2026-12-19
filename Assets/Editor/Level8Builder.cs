using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// =============================================================
// LEVEL 8 BUILDER  (volcano castle)
//
// Re-creates every platform of Level 8 from the Volcano Castle part of the
// platform sheet and adds a boss arena at the end of the level.
//
//   Tools > Level 8 > Rebuild Platforms + Boss Arena
//
// It only touches the "Platform" group (plus the camera bounds and the
// background size, which must grow to cover the arena). The finish point
// is kept and moved to the end of the arena. A backup of the scene is made
// first (Backups/level8/).
// =============================================================
public static class Level8Builder
{
    private const string ScenePath = "Assets/Scenes/Level 8.unity";
    private const string SheetPath = "Assets/Bladebound/Platform/ChatGPT Image Aug 17, 2026, 08_19_34 PM.png";

    private static Dictionary<string, Sprite> sprites;
    private static int solids, traps, decors;
    private static int counter;

    // ---------------------------------------------------------
    [MenuItem("Tools/Level 8/Rebuild Platforms + Boss Arena")]
    public static void Build()
    {
        var scene = EditorSceneManager.GetActiveScene();

        if (scene.path != ScenePath)
        {
            EditorUtility.DisplayDialog("Level 8", "Open Level 8 first.", "OK");
            return;
        }

        if (scene.isDirty)
        {
            EditorUtility.DisplayDialog("Level 8", "Level 8 has unsaved changes. Save or revert them first.", "OK");
            return;
        }

        GameObject platform = GameObject.Find("Platform");

        if (platform == null)
        {
            Debug.LogError("Level8Builder: no 'Platform' group in this scene.");
            return;
        }

        if (platform.transform.Find("Boss Arena") != null)
        {
            Debug.LogWarning("Level8Builder: Level 8 was already rebuilt (Boss Arena exists). Nothing done.");
            return;
        }

        LoadSprites();

        // backup of the scene file
        string root = Directory.GetParent(Application.dataPath).FullName;
        string dir = Path.Combine(root, "Backups/level8");
        Directory.CreateDirectory(dir);
        string backup = Path.Combine(dir, "Level 8.unity.before");

        if (File.Exists(backup))
            backup = Path.Combine(dir, "Level 8.unity.before_" + System.DateTime.Now.ToString("HHmmss"));

        File.Copy(Path.Combine(root, ScenePath), backup);

        // keep the finish point, remove everything else
        Transform finish = platform.transform.Find("Checkpoint");
        Transform keep = finish;

        for (int i = platform.transform.childCount - 1; i >= 0; i--)
        {
            Transform child = platform.transform.GetChild(i);

            if (child == keep)
                continue;

            Object.DestroyImmediate(child.gameObject);
        }

        platform.transform.position = Vector3.zero;

        solids = traps = decors = 0;
        counter = 0;

        BuildPath(platform.transform);
        BuildArena(platform.transform, finish);
        GrowWorld();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        CheckSavedFile(root);

        Debug.Log("Level8Builder: done. solid pieces=" + solids + " spikes=" + traps + " decorations=" + decors + ". Backup: " + backup);
    }

    // ---------------------------------------------------------
    // THE ROUTE
    // ---------------------------------------------------------
    private static void BuildPath(Transform platform)
    {
        // 1. CASTLE GATE  (start)
        Transform g = Group(platform, "01 Castle Gate");
        FloorRun(g, -8.4f, 12.8f, -2.8f);
        Tower(g, -9.0f, -2.8f);
        Tower(g, -9.0f, -2.8f + 2.5f);
        Decor(g, "Volcano_Brazier", -4.5f, -2.8f, 0.05f);
        Decor(g, "Volcano_Brazier", 4.0f, -2.8f, 0.05f);
        Banner(g, 0.0f, -2.8f);
        Banner(g, 8.6f, -2.8f);

        // 2. STAIRS DOWN  (ramp, flipped)
        g = Group(platform, "02 Stairs Down");
        Stairs(g, 15.15f, -2.8f, true);
        FloorRun(g, 17.2f, 24.6f, -5.02f);
        Decor(g, "Volcano_Brazier", 21.5f, -5.02f, 0.05f);
        Decor(g, "Volcano_RopeBridge", 19.6f, -5.02f, 0.05f);

        // 3. MAGMA HALL
        g = Group(platform, "03 Magma Hall");
        Float(g, "Volcano_FloatR", 28.5f, -5.8f, 2.1f, 0.7f);
        Solid(g, "Volcano_BigIsland", 34.5f, -7.0f, 4.4f, 0.9f);
        FloorRun(g, 40.0f, 52.0f, -9.0f);
        SpikeRow(g, 44.5f, 4, -9.0f);
        Float(g, "Volcano_FloatL", 55.0f, -7.5f, 2.1f, 0.7f);
        FloorRun(g, 58.0f, 73.0f, -9.0f);
        SpikeRow(g, 62.0f, 4, -9.0f);
        SpikeRow(g, 69.5f, 3, -9.0f);
        Decor(g, "_44", 50.6f, -9.0f - 0.2f, 0f);
        Decor(g, "Volcano_Brazier", 41.0f, -9.0f, 0.05f);

        // 4. PILLAR CLIMB
        g = Group(platform, "04 Pillar Climb");
        Pillar(g, 76.0f, -7.0f);
        Pillar(g, 80.6f, -4.7f);
        Pillar(g, 85.2f, -2.4f);

        // 5. ROPE WALKWAY
        g = Group(platform, "05 Rope Walkway");
        FloorRun(g, 88.5f, 108.0f, -1.0f);
        Support(g, 92.0f, -1.0f);
        Support(g, 100.0f, -1.0f);
        Support(g, 106.0f, -1.0f);
        Decor(g, "Volcano_RopeBridge", 95.5f, -1.0f, 0.05f);
        Decor(g, "Volcano_RopeBridge", 103.5f, -1.0f, 0.05f);
        SpikeRow(g, 98.0f, 3, -1.0f);
        Decor(g, "Volcano_Brazier", 90.0f, -1.0f, 0.05f);

        // 6. FLOATING DESCENT
        g = Group(platform, "06 Floating Descent");
        Solid(g, "_40", 113.0f, -2.6f, 4.5f, 0.95f);
        Solid(g, "_43", 119.2f, -4.2f, 4.2f, 0.85f);
        Solid(g, "Volcano_BigIsland", 125.5f, -5.8f, 4.4f, 0.9f);

        // 7. FOUNDRY
        g = Group(platform, "07 Foundry");
        FloorRun(g, 130.0f, 160.5f, -7.5f);
        Brick(g, 135.5f, -7.5f);
        SpikeRow(g, 140.5f, 12, -7.5f);
        Solid(g, "_40", 143.0f, -3.8f, 4.5f, 0.95f);
        Solid(g, "_40", 148.2f, -3.8f, 4.5f, 0.95f);
        Brick(g, 155.5f, -7.5f);
        Decor(g, "Volcano_Brazier", 132.0f, -7.5f, 0.05f);
        Decor(g, "Volcano_Brazier", 158.0f, -7.5f, 0.05f);
        Banner(g, 152.5f, -7.5f);

        // 8. THE CLIMB  (ramp up, then islands rising)
        g = Group(platform, "08 The Climb");
        Stairs(g, 162.65f, -7.5f, false);
        Solid(g, "Volcano_BigIsland", 170.0f, -3.0f, 4.4f, 0.9f);
        Solid(g, "_40", 177.3f, -0.6f, 4.5f, 0.95f);
        Float(g, "Volcano_FloatR", 183.6f, 1.8f, 2.1f, 0.7f);
        Solid(g, "Volcano_BigIsland", 189.8f, 4.2f, 4.4f, 0.9f);
        Solid(g, "_40", 196.2f, 6.4f, 4.5f, 0.95f);

        // 9. UPPER WALKWAY
        g = Group(platform, "09 Upper Walkway");
        FloorRun(g, 201.0f, 238.0f, 8.0f);
        Brick(g, 210.0f, 8.0f);
        SpikeRow(g, 215.0f, 3, 8.0f);
        Brick(g, 224.0f, 8.0f);
        SpikeRow(g, 229.0f, 3, 8.0f);
        Decor(g, "Volcano_Brazier", 206.0f, 8.0f, 0.05f);
        Decor(g, "Volcano_Brazier", 220.0f, 8.0f, 0.05f);
        Decor(g, "Volcano_Brazier", 234.0f, 8.0f, 0.05f);
        Banner(g, 203.5f, 8.0f);
        Support(g, 205.0f, 8.0f);
        Support(g, 217.0f, 8.0f);
        Support(g, 227.0f, 8.0f);
        Support(g, 236.0f, 8.0f);
    }

    // ---------------------------------------------------------
    // THE BOSS ARENA
    // ---------------------------------------------------------
    private static void BuildArena(Transform platform, Transform finish)
    {
        float S = 10.22f;   // surface of the arena

        Transform g = Group(platform, "Boss Arena");

        // ramp up into the arena
        Stairs(g, 240.35f, 8.0f, false);

        // the arena floor, with a castle foundation under it
        FloorRun(g, 242.0f, 308.4f, S);

        for (int row = 0; row < 2; row++)
            for (float x = 243.4f; x < 307.0f; x += 3.1f)
                BrickDecor(g, x, S - 2.3f - row * 1.75f);

        // walls that close the arena on the right
        Tower(g, 305.5f, S);
        Tower(g, 305.5f, S + 2.5f);
        Tower(g, 305.5f, S + 5.0f);

        // ledges to dodge on
        Solid(g, "Volcano_BigIsland", 257.0f, S + 3.5f, 4.4f, 0.9f);
        Solid(g, "Volcano_BigIsland", 289.0f, S + 3.5f, 4.4f, 0.9f);
        Solid(g, "_40", 273.0f, S + 6.8f, 4.5f, 0.95f);
        Float(g, "Volcano_FloatL", 265.0f, S + 5.2f, 2.1f, 0.7f);
        Float(g, "Volcano_FloatR", 281.0f, S + 5.2f, 2.1f, 0.7f);

        // dressing
        float[] braziers = { 250.0f, 262.0f, 284.0f, 296.0f };

        foreach (float x in braziers)
            Decor(g, "Volcano_Brazier", x, S, 0.05f);

        Banner(g, 247.5f, S);
        Banner(g, 298.0f, S);

        for (float x = 254.0f; x <= 296.0f; x += 14.0f)
        {
            GameObject col = Decor(g, "_42", x, S, 0.1f, 0.62f);   // darker, behind: back colonnade
            col.transform.position = new Vector3(x, col.transform.position.y, -0.1f);
        }

        Decor(g, "Volcano_SpikeRock", 273.0f, S, 0.1f, 0.75f);

        // the finish point stays, at the end of the arena
        if (finish != null)
        {
            finish.SetParent(g, true);
            finish.position = new Vector3(301.5f, S + 1.55f, -0.2f);

            for (int i = 0; i < 3; i++)
                BrickDecor(g, 301.5f, S + 0.9f + i * 1.75f);
        }

        // markers for the boss that comes later
        Marker(g, "BossSpawnPoint", new Vector3(282.0f, S + 0.2f, 0f));
        Marker(g, "ArenaLeftEdge", new Vector3(246.5f, S, 0f));
        Marker(g, "ArenaRightEdge", new Vector3(304.0f, S, 0f));
        Marker(g, "ArenaCenter", new Vector3(275.0f, S, 0f));

        GameObject entrance = new GameObject("BossArenaEntrance");
        entrance.transform.SetParent(g, false);
        entrance.transform.position = new Vector3(246.0f, S + 3.0f, 0f);
        BoxCollider2D trig = entrance.AddComponent<BoxCollider2D>();
        trig.isTrigger = true;
        trig.size = new Vector2(1.5f, 7.0f);
    }

    // the camera bounds and the background have to cover the arena
    private static void GrowWorld()
    {
        GameObject bm = GameObject.Find("BOUNDMAN");

        if (bm != null)
        {
            BoxCollider2D box = bm.GetComponent<BoxCollider2D>();
            float right = box.bounds.max.x;
            float want = 322.0f;

            if (right < want)
            {
                float add = want - right;
                box.size = new Vector2(box.size.x + add, box.size.y);
                box.offset = new Vector2(box.offset.x + add * 0.5f, box.offset.y);
            }
        }

        GameObject bg = GameObject.Find("background");

        if (bg != null)
        {
            SpriteRenderer sr = bg.GetComponent<SpriteRenderer>();
            float left = sr.bounds.min.x;
            float right = sr.bounds.max.x;

            if (right < 345.0f)
            {
                float factor = (345.0f - left) / (right - left);
                Vector3 s = bg.transform.localScale;
                bg.transform.localScale = new Vector3(s.x * factor, s.y, s.z);
                Vector3 p = bg.transform.position;
                bg.transform.position = new Vector3(left + (right - left) * factor * 0.5f, p.y, p.z);
            }
        }
    }

    // ---------------------------------------------------------
    // PIECES
    // ---------------------------------------------------------
    private static void LoadSprites()
    {
        sprites = new Dictionary<string, Sprite>();

        foreach (Object o in AssetDatabase.LoadAllAssetRepresentationsAtPath(SheetPath))
        {
            Sprite s = o as Sprite;

            if (s == null)
                continue;

            sprites[s.name] = s;

            int us = s.name.LastIndexOf('_');

            if (us >= 0 && s.name.StartsWith("ChatGPT"))
                sprites[s.name.Substring(us)] = s;   // "_37"
        }
    }

    private static Sprite Spr(string key)
    {
        Sprite s;

        if (sprites.TryGetValue(key, out s))
            return s;

        Debug.LogError("Level8Builder: sprite not found: " + key);
        return null;
    }

    private static Transform Group(Transform parent, string name)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    private static GameObject Make(Transform parent, string label, Sprite sp, Vector2 pos, int order, bool solid)
    {
        GameObject go = new GameObject(label + " (" + (counter++) + ")");
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(pos.x, pos.y, 0f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sp;
        sr.sortingOrder = order;

        if (solid)
        {
            go.layer = 7;
            go.tag = "Ground";
        }

        return go;
    }

    // a solid piece whose top (minus a small rim) is at surfaceY
    private static GameObject Solid(Transform parent, string key, float x, float surfaceY, float colW, float colH)
    {
        Sprite sp = Spr(key);
        float h = sp.bounds.size.y;
        float inset = 0.12f;
        float cy = surfaceY - (h * 0.5f - inset);

        GameObject go = Make(parent, key, sp, new Vector2(x, cy), 1, true);

        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.size = new Vector2(colW, colH);
        box.offset = new Vector2(0f, (h * 0.5f - inset) - colH * 0.5f);

        solids++;
        return go;
    }

    private static GameObject Float(Transform parent, string key, float x, float surfaceY, float colW, float colH)
    {
        return Solid(parent, key, x, surfaceY, colW, colH);
    }

    private static void FloorRun(Transform parent, float x0, float x1, float surfaceY)
    {
        const float w = 5.09f;
        float len = x1 - x0;
        int n = Mathf.Max(1, Mathf.CeilToInt((len - w) / 4.6f) + 1);

        for (int i = 0; i < n; i++)
        {
            float cx = n == 1 ? (x0 + x1) * 0.5f : x0 + w * 0.5f + i * (len - w) / (n - 1);
            Solid(parent, "Volcano_FlatSlab", cx, surfaceY, 4.9f, 1.3f);
        }
    }

    private static void Pillar(Transform parent, float x, float surfaceY)
    {
        Solid(parent, "_42", x, surfaceY, 1.8f, 3.3f);
    }

    private static void Brick(Transform parent, float x, float surfaceY)
    {
        // a low wall to jump over
        Solid(parent, "_37", x, surfaceY + 1.7f, 3.0f, 1.7f);
    }

    private static void Tower(Transform parent, float x, float baseY)
    {
        Solid(parent, "_38", x, baseY + 2.4f, 2.0f, 2.45f);
    }

    // a decorative post under a walkway (behind it)
    private static void Support(Transform parent, float x, float surfaceY)
    {
        Sprite sp = Spr("_42");
        float h = sp.bounds.size.y;
        float top = surfaceY - 0.6f;
        Make(parent, "Support", sp, new Vector2(x, top - h * 0.5f + 0.12f), 0, false);
        decors++;
    }

    private static GameObject Decor(Transform parent, string key, float x, float baseY, float sunk)
    {
        return Decor(parent, key, x, baseY, sunk, 1f);
    }

    // base of the sprite stands on baseY
    private static GameObject Decor(Transform parent, string key, float x, float baseY, float sunk, float tint)
    {
        Sprite sp = Spr(key);
        float h = sp.bounds.size.y;
        GameObject go = Make(parent, "Decor " + key, sp, new Vector2(x, baseY + h * 0.5f - sunk), 0, false);

        if (tint < 0.999f)
            go.GetComponent<SpriteRenderer>().color = new Color(tint, tint, tint, 1f);

        // decorations sit in front of the background (z) but behind the platforms (order)
        go.transform.position = new Vector3(go.transform.position.x, go.transform.position.y, -0.2f);

        decors++;
        return go;
    }

    // a dark brick piece used for walls behind banners and for the arena foundation
    private static void BrickDecor(Transform parent, float x, float y)
    {
        GameObject go = Make(parent, "Wall", Spr("_37"), new Vector2(x, y), 0, false);
        go.transform.position = new Vector3(x, y, -0.15f);
        go.GetComponent<SpriteRenderer>().color = new Color(0.5f, 0.46f, 0.52f, 1f);
        decors++;
    }

    // a banner hangs from a brick wall
    private static void Banner(Transform parent, float x, float floorY)
    {
        for (int i = 0; i < 3; i++)
            BrickDecor(parent, x, floorY + 0.9f + i * 1.75f);

        GameObject b = Decor(parent, "_47", x, floorY, 0f);
        b.transform.position = new Vector3(x, floorY + 3.3f, -0.2f);
    }

    // a row of spikes standing on surfaceY (they hurt, like the old ones)
    private static void SpikeRow(Transform parent, float x0, int count, float surfaceY)
    {
        Sprite sp = Spr("_39");

        for (int i = 0; i < count; i++)
        {
            GameObject go = Make(parent, "Spike", sp, new Vector2(x0 + i * 1.0f, surfaceY + 0.53f), 2, true);

            BoxCollider2D box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(1.19f, 1.51f);
            box.offset = new Vector2(0f, -0.12f);

            TrapDamage trap = go.AddComponent<TrapDamage>();
            SerializedObject so = new SerializedObject(trap);
            so.FindProperty("damage").intValue = 3;
            so.FindProperty("damageInterval").floatValue = 0.5f;
            so.ApplyModifiedPropertiesWithoutUndo();

            traps++;
        }
    }

    // a walkable ramp. flipped = high on the left, going down to the right.
    private static void Stairs(Transform parent, float x, float topY, bool flipped)
    {
        Sprite sp = Spr("Volcano_Stairs");

        // the flat top of the ramp piece is 1.35 above its centre
        float cy = topY - 1.35f;

        // for the unflipped ramp 'topY' is the floor the ramp starts from (its low end is 0.87 below the centre)
        if (!flipped)
            cy = topY + 0.87f;

        GameObject go = Make(parent, "Stairs", sp, new Vector2(x, cy), 1, true);
        go.GetComponent<SpriteRenderer>().flipX = flipped;

        PolygonCollider2D poly = go.AddComponent<PolygonCollider2D>();
        Vector2[] pts =
        {
            new Vector2(-2.35f, -1.53f),
            new Vector2(-2.35f, -0.87f),
            new Vector2(0.95f, 1.23f),
            new Vector2(2.35f, 1.35f),
            new Vector2(2.35f, -1.53f)
        };

        if (flipped)
        {
            for (int i = 0; i < pts.Length; i++)
                pts[i].x = -pts[i].x;
        }

        poly.pathCount = 1;
        poly.SetPath(0, pts);

        solids++;
    }

    private static void Marker(Transform parent, string name, Vector3 pos)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
    }

    // ---------------------------------------------------------
    // the file on disk must really contain the new level
    // ---------------------------------------------------------
    private static void CheckSavedFile(string projectRoot)
    {
        string text = File.ReadAllText(Path.Combine(projectRoot, ScenePath));

        string[] mustHave = { "Boss Arena", "BossSpawnPoint", "BossArenaEntrance", "01 Castle Gate", "09 Upper Walkway", "Checkpoint" };

        foreach (string n in mustHave)
        {
            if (!text.Contains("m_Name: " + n))
                Debug.LogError("Level8Builder: the saved scene file is missing '" + n + "'.");
        }
    }
}
