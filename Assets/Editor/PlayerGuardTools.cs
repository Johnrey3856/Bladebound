using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

// Slices "Skills 2.png" (the Guard skill) into guard_* sprites and wires them into PlayerGuard.
public static class PlayerGuardTools
{
    public const string Src = "Assets/Bladebound/Player/Skills/Skills 2.png";
    public const string SrcV2 = "Assets/Bladebound/Player/Skills/Skills v2.png";
    public const string Sheet = "Assets/Bladebound/Player/Skills/Guard_uniform.png";
    private const int CellW = 224, CellH = 192, CharX = 100, FeetMargin = 16;
    private const float FeetBelowPivot = 72f;      // same as the Warrior sprite (pixels at 32 ppu)

    private class G { public string name; public int x0, y0, x1, y1; public G(string n, int a, int b, int c, int d) { name = n; x0 = a; y0 = b; x1 = c; y1 = d; } }

    private static List<G> Frames()
    {
        List<G> l = new List<G>();
        // cells (x0, yTop, x1, yBottom) measured on the sheet; the label plates on the left are left out
        int[] idleX = { 236, 442, 644, 856 };
        int[] raiseX = { 233, 433, 638, 849 };
        int[] holdX = { 228, 433, 641, 845, 1024 };
        int[] blockX = { 236, 429, 633, 833, 991, 1149 };
        int[] retX = { 230, 432, 641, 845 };

        for (int i = 0; i < idleX.Length; i++) l.Add(new G("guard_idle_" + i, idleX[i], 194, idleX[i] + 160, 363));
        for (int i = 0; i < raiseX.Length; i++) l.Add(new G("guard_raise_" + i, raiseX[i], 391, raiseX[i] + 164, 559));
        for (int i = 0; i < holdX.Length; i++) l.Add(new G("guard_hold_" + i, holdX[i], 589, holdX[i] + 158, 763));
        for (int i = 0; i < blockX.Length; i++) l.Add(new G("guard_block_" + i, blockX[i], 796, blockX[i] + (i == 0 ? 163 : (i == 1 ? 194 : (i == 2 ? 199 : 158))), 977));
        for (int i = 0; i < retX.Length; i++) l.Add(new G("guard_return_" + i, retX[i], 988, retX[i] + 162, 1156));
        return l;
    }

    public static string Slice()
    {
        StringBuilder sb = new StringBuilder();
        string full = System.IO.Path.GetFullPath(Src);
        Texture2D t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        ImageConversion.LoadImage(t, System.IO.File.ReadAllBytes(full));
        int W = t.width, H = t.height;
        Color32[] px = t.GetPixels32();                 // row 0 = bottom
        Object.DestroyImmediate(t);

        TextureImporter ti = AssetImporter.GetAtPath(Src) as TextureImporter;
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Multiple;
        ti.spritePixelsPerUnit = 33f;
        ti.filterMode = FilterMode.Point;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.SaveAndReimport();

        SpriteDataProviderFactories fac = new SpriteDataProviderFactories();
        fac.Init();
        ISpriteEditorDataProvider dp = fac.GetSpriteEditorDataProviderFromObject(ti);
        dp.InitSpriteEditorDataProvider();

        List<SpriteRect> rects = new List<SpriteRect>();
        List<SpriteNameFileIdPair> pairs = new List<SpriteNameFileIdPair>();

        foreach (G g in Frames())
        {
            // tight box of the opaque pixels inside the cell
            int bx0 = W, by0 = H, bx1 = -1, by1 = -1;
            for (int yTop = g.y0; yTop < g.y1 && yTop < H; yTop++)
            {
                int row = H - 1 - yTop;
                for (int x = g.x0; x < g.x1 && x < W; x++)
                {
                    if (px[row * W + x].a < 40) continue;
                    if (x < bx0) bx0 = x; if (x > bx1) bx1 = x;
                    if (yTop < by0) by0 = yTop; if (yTop > by1) by1 = yTop;
                }
            }

            if (bx1 < 0) { sb.AppendLine("EMPTY " + g.name); continue; }

            float w = bx1 - bx0 + 1, h = by1 - by0 + 1;
            float cellCenterX = (g.x0 + g.x1) * 0.5f;

            SpriteRect sr = new SpriteRect();
            sr.name = g.name;
            sr.spriteID = GUID.Generate();
            sr.rect = new Rect(bx0, H - 1 - by1, w, h);
            sr.alignment = SpriteAlignment.Custom;
            sr.pivot = new Vector2((cellCenterX - bx0) / w, FeetBelowPivot / h);
            rects.Add(sr);
            pairs.Add(new SpriteNameFileIdPair(sr.name, sr.spriteID));
            sb.AppendLine(g.name + " " + (int)w + "x" + (int)h);
        }

        dp.SetSpriteRects(rects.ToArray());
        ISpriteNameFileIdDataProvider nameProvider = dp.GetDataProvider<ISpriteNameFileIdDataProvider>();
        nameProvider.SetNameFileIdPairs(pairs);
        dp.Apply();
        ti.SaveAndReimport();
        AssetDatabase.Refresh();
        return sb.ToString();
    }

    // Every frame is copied into the same fixed-size cell: the body centre and the feet sit at the same
    // place in every frame, so the animation keeps one height and width.
    public static string BuildUniform()
    {
        StringBuilder sb = new StringBuilder();
        string full = System.IO.Path.GetFullPath(Src);
        Texture2D t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        ImageConversion.LoadImage(t, System.IO.File.ReadAllBytes(full));
        int W = t.width, H = t.height;
        Color32[] px = t.GetPixels32();
        Object.DestroyImmediate(t);

        List<G> frames = Frames();
        int cols = 6;
        int rows = (frames.Count + cols - 1) / cols;
        Texture2D o = new Texture2D(cols * CellW, rows * CellH, TextureFormat.RGBA32, false);
        Color32[] op = new Color32[o.width * o.height];

        for (int k = 0; k < frames.Count; k++)
        {
            G g = frames[k];
            int bx0 = W, bx1 = -1, by0 = H, by1 = -1;
            for (int yTop = g.y0; yTop < g.y1 && yTop < H; yTop++)
                for (int x = g.x0; x < g.x1 && x < W; x++)
                {
                    if (px[(H - 1 - yTop) * W + x].a < 40) continue;
                    if (x < bx0) bx0 = x; if (x > bx1) bx1 = x;
                    if (yTop < by0) by0 = yTop; if (yTop > by1) by1 = yTop;
                }

            if (bx1 < 0) continue;

            // body centre: the middle of the cell, except in the block row where the flash sticks out on the right
            int cx = g.name.StartsWith("guard_block_") ? g.x0 + (g.name == "guard_block_0" ? 81 : 80) : (g.x0 + g.x1) / 2;

            int col = k % cols, row = k / cols;
            int cellX = col * CellW;
            int cellYBottom = o.height - (row + 1) * CellH;        // bottom-up row of the cell's bottom edge

            for (int yTop = by0; yTop <= by1; yTop++)
                for (int x = bx0; x <= bx1; x++)
                {
                    Color32 c = px[(H - 1 - yTop) * W + x];
                    if (c.a == 0) continue;
                    int dx = cellX + CharX + (x - cx);
                    int dy = cellYBottom + FeetMargin + (by1 - yTop);
                    if (dx < cellX || dx >= cellX + CellW || dy < cellYBottom || dy >= cellYBottom + CellH) continue;
                    op[dy * o.width + dx] = c;
                }
        }

        o.SetPixels32(op);
        System.IO.File.WriteAllBytes(System.IO.Path.GetFullPath(Sheet), ImageConversion.EncodeToPNG(o));
        Object.DestroyImmediate(o);
        AssetDatabase.ImportAsset(Sheet, ImportAssetOptions.ForceUpdate);

        TextureImporter ti = AssetImporter.GetAtPath(Sheet) as TextureImporter;
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Multiple;
        ti.spritePixelsPerUnit = 33f;
        ti.filterMode = FilterMode.Point;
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
        int totalH = rows * CellH;

        for (int k = 0; k < frames.Count; k++)
        {
            int col = k % cols, row = k / cols;
            SpriteRect sr = new SpriteRect();
            sr.name = frames[k].name;
            sr.spriteID = GUID.Generate();
            sr.rect = new Rect(col * CellW, totalH - (row + 1) * CellH, CellW, CellH);
            sr.alignment = SpriteAlignment.Custom;
            sr.pivot = new Vector2(CharX / (float)CellW, (FeetMargin + FeetBelowPivot) / CellH);
            rects.Add(sr);
            pairs.Add(new SpriteNameFileIdPair(sr.name, sr.spriteID));
        }

        dp.SetSpriteRects(rects.ToArray());
        dp.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(pairs);
        dp.Apply();
        ti.SaveAndReimport();
        AssetDatabase.Refresh();
        return "cells "+frames.Count+" of "+CellW+"x"+CellH;
    }

    // "Skills v2.png": 5 rows (idle 8, raise 8, hold 8, block 8, return 7). Every frame is copied into the same
    // fixed-size cell: the body centre and the feet sit at the same place in every frame.
    private static readonly int[][] V2Rows = new int[][] {
        new int[] { 2, 3, 4, 5, 6, 7, 8, 9 },
        new int[] { 11, 12, 13, 14, 15, 16, 17, 18 },
        new int[] { 20, 21, 22, 23, 24, 25, 26, 27 },
        new int[] { 29, 30, 31, 32, 33, 34, 35, 36 },
        new int[] { 38, 39, 40, 41, 42, 43, 44 } };
    private static readonly string[] V2Names = { "guard_idle_", "guard_raise_", "guard_hold_", "guard_block_", "guard_return_" };
    private static readonly int[] V2Feet = { 299, 429, 569, 718, 847 };            // sheet y (from the top) of the feet in each row
    private static readonly int[] V2ClipTop = { 168, 306, 441, 586, 736 };
    private static readonly int[] V2ClipBottom = { 305, 440, 590, 735, 880 };

    public static string BuildUniformV2()
    {
        StringBuilder sb = new StringBuilder();
        List<int[]> comps = MushroomTools.Comps(SrcV2);
        Texture2D t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        ImageConversion.LoadImage(t, System.IO.File.ReadAllBytes(System.IO.Path.GetFullPath(SrcV2)));
        int W = t.width, H = t.height;
        Color32[] px = t.GetPixels32();
        Object.DestroyImmediate(t);

        int cols = 8, rows = V2Rows.Length;
        Texture2D o = new Texture2D(cols * CellW, rows * CellH, TextureFormat.RGBA32, false);
        Color32[] op = new Color32[o.width * o.height];
        List<string> names = new List<string>();

        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < V2Rows[r].Length; c++)
            {
                int[] box = comps[V2Rows[r][c]];
                int cx = box[0] + Mathf.Min(box[2], 103) / 2;
                int clipX0 = box[0] - 4, clipX1 = box[0] + 138;
                int cellX = c * CellW;
                int cellYBottom = o.height - (r + 1) * CellH;

                for (int yTop = V2ClipTop[r]; yTop < V2ClipBottom[r]; yTop++)
                    for (int x = clipX0; x < clipX1; x++)
                    {
                        Color32 col = px[(H - 1 - yTop) * W + x];
                        if (col.a < 20) continue;
                        int dx = cellX + CharX + (x - cx);
                        int dy = cellYBottom + FeetMargin + (V2Feet[r] - yTop);
                        if (dx < cellX || dx >= cellX + CellW || dy < cellYBottom || dy >= cellYBottom + CellH) continue;
                        op[dy * o.width + dx] = col;
                    }

                names.Add(V2Names[r] + c);
            }
        }

        o.SetPixels32(op);
        System.IO.File.WriteAllBytes(System.IO.Path.GetFullPath(Sheet), ImageConversion.EncodeToPNG(o));
        int totalH = o.height;
        Object.DestroyImmediate(o);
        AssetDatabase.ImportAsset(Sheet, ImportAssetOptions.ForceUpdate);

        TextureImporter ti = AssetImporter.GetAtPath(Sheet) as TextureImporter;
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Multiple;
        ti.spritePixelsPerUnit = 33f;
        ti.filterMode = FilterMode.Point;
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
        int k = 0;
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < V2Rows[r].Length; c++)
            {
                SpriteRect sr = new SpriteRect();
                sr.name = names[k++];
                sr.spriteID = GUID.Generate();
                sr.rect = new Rect(c * CellW, totalH - (r + 1) * CellH, CellW, CellH);
                sr.alignment = SpriteAlignment.Custom;
                sr.pivot = new Vector2(CharX / (float)CellW, (FeetMargin + FeetBelowPivot) / CellH);
                rects.Add(sr);
                pairs.Add(new SpriteNameFileIdPair(sr.name, sr.spriteID));
            }

        dp.SetSpriteRects(rects.ToArray());
        dp.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(pairs);
        dp.Apply();
        ti.SaveAndReimport();
        AssetDatabase.Refresh();
        return "v2 cells " + names.Count + " of " + CellW + "x" + CellH;
    }

    public static Sprite[] Get(string prefix, int count)
    {
        Sprite[] all = new Sprite[count];
        Dictionary<string, Sprite> d = new Dictionary<string, Sprite>();
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(Sheet))
        {
            Sprite s = o as Sprite;
            if (s != null) d[s.name] = s;
        }
        for (int i = 0; i < count; i++) d.TryGetValue(prefix + i, out all[i]);
        return all;
    }

    public static string Wire()
    {
        GameObject pl = GameObject.Find("Warrior_1");
        PlayerGuard g = pl.GetComponent<PlayerGuard>();
        if (g == null) g = pl.AddComponent<PlayerGuard>();
        g.idle = Get("guard_idle_", 4);
        g.raise = Get("guard_raise_", 4);
        g.hold = Get("guard_hold_", 5);
        g.block = Get("guard_block_", 6);
        g.recover = Get("guard_return_", 4);
        EditorUtility.SetDirty(g);
        return "wired " + g.hold.Length + " hold frames";
    }
}
