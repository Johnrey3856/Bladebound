using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

// Cuts the Berserker (Phase 2) sheet into uniform cells: every frame has the helmet on the same x and the feet on the same y.
public static class BerserkerTools
{
    public const string Src = "Assets/Bladebound/Player/Berserker mode.png";
    public const string Sheet = "Assets/Bladebound/Player/Berserker/Berserker_uniform.png";
    public const int CellW = 360, CellH = 240, AnchorX = 150, FeetY = 50, Cols = 8;
    public const float Ppu = 28f;
    public const float FeetBelowPivotPx = 2.1f * 28f;

    public class Row { public string name; public int y0, y1, x0, x1, count; public bool lying; public Row(string n, int a, int b, int c, int d, int k, bool l) { name = n; y0 = a; y1 = b; x0 = c; x1 = d; count = k; lying = l; } }

    public static Row[] Rows = new Row[]
    {
        new Row("idle", 140, 268, 158, 1312, 7, false),
        new Row("run", 268, 404, 158, 1312, 8, false),
        new Row("atk1", 404, 540, 158, 1312, 8, false),
        new Row("atk2", 540, 672, 158, 1312, 7, false),
        new Row("whirl", 672, 808, 158, 1312, 7, false),
        new Row("dash", 808, 938, 158, 1312, 6, false),
        new Row("hurt", 938, 1062, 158, 940, 5, false),
        new Row("dead", 1062, 1190, 158, 1312, 5, true),
    };

    // helmet centres (x) of every frame, measured from the density of the grey helmet pixels
    static int[][] Centers = new int[][]
    {
        new int[] { 216, 343, 473, 600, 727, 855, 981 },
        new int[] { 216, 341, 472, 598, 723, 851, 983, 1128 },
        new int[] { 229, 355, 474, 602, 740, 920, 1073, 1216 },
        new int[] { 228, 362, 485, 626, 787, 920, 1146 },
        new int[] { 227, 349, 480, 615, 779, 953, 1140 },
        new int[] { 225, 375, 545, 717, 891, 1071 },
        new int[] { 229, 375, 524, 685, 850 },
        null
    };

    static bool Gray(Color32 c) { return c.a > 200 && c.r < 115 && c.g < 115 && c.b < 125 && c.r > 35 && c.b >= c.r - 5 && Mathf.Abs(c.r - c.g) < 22; }
    static bool Dark(Color32 c) { return c.a > 200 && c.r < 85 && c.g < 85 && c.b < 95; }

    static int Median(List<int> l) { l.Sort(); return l[l.Count / 2]; }

    public static string Build(bool write)
    {
        StringBuilder sb = new StringBuilder();
        Texture2D t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        ImageConversion.LoadImage(t, System.IO.File.ReadAllBytes(System.IO.Path.GetFullPath(Src)));
        int W = t.width, H = t.height;
        Color32[] px = t.GetPixels32();
        Object.DestroyImmediate(t);

        System.Func<int, int, Color32> P = (x, yTop) => px[(H - 1 - yTop) * W + x];

        Texture2D o = new Texture2D(Cols * CellW, Rows.Length * CellH, TextureFormat.RGBA32, false);
        Color32[] op = new Color32[o.width * o.height];

        for (int r = 0; r < Rows.Length; r++)
        {
            Row row = Rows[r];
            int[] cx = new int[row.count];
            int[] bounds = new int[row.count + 1];

            if (!row.lying)
            {
                int[] tab = Centers[r];
                for (int k = 0; k < row.count; k++) cx[k] = tab[k];

                bounds[0] = row.x0;
                bounds[row.count] = row.x1;
                for (int k = 1; k < row.count; k++)
                {
                    int lo = cx[k - 1] + 50, hi = cx[k] - 45, best = lo, bestCount = int.MaxValue;
                    if (hi < lo) { lo = (cx[k - 1] + cx[k]) / 2 - 10; hi = lo + 20; }
                    for (int x = lo; x <= hi; x++)
                    {
                        int cnt = 0;
                        for (int y = row.y0; y < row.y1; y++) if (P(x, y).a >= 40) cnt++;
                        if (cnt < bestCount) { bestCount = cnt; best = x; }
                    }
                    bounds[k] = best;
                }
            }
            else
            {
                int[] manual = { 158, 375, 607, 817, 1023, 1312 };
                for (int k = 0; k <= row.count; k++) bounds[k] = manual[k];
            }

            // the row's feet line = median of each frame's lowest dark (boots) pixel
            List<int> feet = new List<int>();
            if (!row.lying)
            {
                for (int k = 0; k < row.count; k++)
                {
                    int bottom = -1;
                    for (int y = row.y1 - 1; y >= row.y0 && bottom < 0; y--)
                    {
                        int cnt = 0;
                        for (int x = bounds[k]; x < bounds[k + 1]; x++) if (Dark(P(x, y))) cnt++;
                        if (cnt >= 4) bottom = y;
                    }
                    if (bottom >= 0) feet.Add(bottom);
                }
            }
            int baseline = feet.Count > 0 ? Median(feet) : row.y1 - 1;
            sb.AppendLine(row.name + " feet line y=" + baseline);

            for (int k = 0; k < row.count; k++)
            {
                int ax, ay;     // anchor in the source sheet (yTop coordinates)
                int xa = bounds[k], xb = bounds[k + 1];
                int yA = row.y0, yB = row.y1;

                if (row.lying)
                {
                    if (k == 4) yA = 1030;
                    int bx0 = W, bx1 = -1, by1 = -1;
                    for (int y = yA; y < yB; y++) for (int x = xa; x < xb; x++) { if (P(x, y).a < 40) continue; if (y < 1062 && x < 1030) continue; if (x < bx0) bx0 = x; if (x > bx1) bx1 = x; if (y > by1) by1 = y; }
                    ax = (bx0 + bx1) / 2; ay = by1;
                }
                else { ax = cx[k]; ay = baseline; }

                int ox = (k % Cols) * CellW, oy = (Rows.Length - 1 - r) * CellH;

                for (int y = yA; y < yB; y++)
                    for (int x = xa; x < xb; x++)
                    {
                        Color32 c = P(x, y);
                        if (c.a < 40) continue;
                        if (row.lying && y < 1062 && x < 1030) continue;
                        int cellX = AnchorX + (x - ax);
                        int cellFromBottom = FeetY + (ay - y);
                        if (cellX < 0 || cellX >= CellW || cellFromBottom < 0 || cellFromBottom >= CellH) continue;
                        op[(oy + cellFromBottom) * o.width + ox + cellX] = c;
                    }
            }
        }

        if (write)
        {
            o.SetPixels32(op); o.Apply();
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(Sheet)));
            System.IO.File.WriteAllBytes(System.IO.Path.GetFullPath(Sheet), ImageConversion.EncodeToPNG(o));
            AssetDatabase.ImportAsset(Sheet, ImportAssetOptions.ForceUpdate);
        }
        Object.DestroyImmediate(o);
        return sb.ToString();
    }

    public static string Slice()
    {
        TextureImporter ti = AssetImporter.GetAtPath(Sheet) as TextureImporter;
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Multiple;
        ti.spritePixelsPerUnit = Ppu;
        ti.filterMode = FilterMode.Point;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        ti.maxTextureSize = 4096;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.SaveAndReimport();

        SpriteDataProviderFactories fac = new SpriteDataProviderFactories();
        fac.Init();
        ISpriteEditorDataProvider dp = fac.GetSpriteEditorDataProviderFromObject(ti);
        dp.InitSpriteEditorDataProvider();

        List<SpriteRect> rects = new List<SpriteRect>();
        List<SpriteNameFileIdPair> pairs = new List<SpriteNameFileIdPair>();
        int rowsN = Rows.Length;

        for (int r = 0; r < rowsN; r++)
            for (int k = 0; k < Rows[r].count; k++)
            {
                SpriteRect sr = new SpriteRect();
                sr.name = "bz_" + Rows[r].name + "_" + k;
                sr.spriteID = GUID.Generate();
                sr.rect = new Rect((k % Cols) * CellW, (rowsN - 1 - r) * CellH, CellW, CellH);
                sr.alignment = SpriteAlignment.Custom;
                sr.pivot = new Vector2(AnchorX / (float)CellW, (FeetY + FeetBelowPivotPx) / CellH);
                rects.Add(sr);
                pairs.Add(new SpriteNameFileIdPair(sr.name, sr.spriteID));
            }

        dp.SetSpriteRects(rects.ToArray());
        dp.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(pairs);
        dp.Apply();
        ti.SaveAndReimport();
        AssetDatabase.Refresh();
        return rects.Count + " sprites";
    }
}
