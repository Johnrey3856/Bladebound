using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

// Slices "Each level v2.png" into Level_01 .. Level_12 and Back.
public static class LevelSelectV2Tools
{
    public const string Sheet = "Assets/Bladebound/Backgrounds/Each level v2.png";

    // x position (inside [lo, hi]) where the fewest opaque pixels cross a vertical line of the band
    private static int BestGapX(Color32[] px, int W, int H, int lo, int hi, int yTop0, int yTop1)
    {
        int best = lo, bestCount = int.MaxValue;
        for (int x = lo; x <= hi; x++)
        {
            int count = 0;
            for (int yTop = yTop0; yTop < yTop1; yTop++)
                if (px[(H - 1 - yTop) * W + x].a >= 40) count++;
            if (count < bestCount || (count == bestCount && Mathf.Abs(x - (lo + hi) / 2) < Mathf.Abs(best - (lo + hi) / 2)))
            { best = x; bestCount = count; }
        }
        return best;
    }

    private static int BestGapY(Color32[] px, int W, int H, int lo, int hi, int x0, int x1)
    {
        int best = lo, bestCount = int.MaxValue;
        for (int y = lo; y <= hi; y++)
        {
            int count = 0;
            for (int x = x0; x < x1; x++)
                if (px[(H - 1 - y) * W + x].a >= 40) count++;
            if (count < bestCount || (count == bestCount && Mathf.Abs(y - (lo + hi) / 2) < Mathf.Abs(best - (lo + hi) / 2)))
            { best = y; bestCount = count; }
        }
        return best;
    }

    public static string Slice()
    {
        StringBuilder sb = new StringBuilder();
        Texture2D t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        ImageConversion.LoadImage(t, System.IO.File.ReadAllBytes(System.IO.Path.GetFullPath(Sheet)));
        int W = t.width, H = t.height;
        Color32[] px = t.GetPixels32();
        Object.DestroyImmediate(t);

        // rows first (a gap between two rows of cards), then the columns inside each row
        int[] rowEdges = new int[5];
        rowEdges[0] = 0;
        rowEdges[1] = 309;
        rowEdges[2] = 589;
        rowEdges[3] = 863;
        rowEdges[4] = H;
        sb.AppendLine("rows " + rowEdges[1] + " " + rowEdges[2] + " " + rowEdges[3]);

        List<SpriteRect> rects = new List<SpriteRect>();
        List<SpriteNameFileIdPair> pairs = new List<SpriteNameFileIdPair>();

        for (int r = 0; r < 4; r++)
        {
            int y0 = rowEdges[r], y1 = rowEdges[r + 1];
            int mid0 = y0 + (y1 - y0) / 3, mid1 = y0 + (y1 - y0) * 2 / 3;

            int[] colEdges;

            if (r < 3)
            {
                colEdges = new int[5];
                colEdges[0] = 0;
                colEdges[1] = 389;
                colEdges[2] = 765;
                colEdges[3] = 1147;
                colEdges[4] = W;
            }
            else
            {
                colEdges = new int[] { 0, 700 };               // the Back button
            }

            int cells = colEdges.Length - 1;

            for (int c = 0; c < cells; c++)
            {
                int bx0 = W, by0 = H, bx1 = -1, by1 = -1;

                for (int yTop = y0; yTop < y1; yTop++)
                    for (int x = colEdges[c]; x < colEdges[c + 1]; x++)
                    {
                        if (px[(H - 1 - yTop) * W + x].a < 40) continue;
                        if (x < bx0) bx0 = x; if (x > bx1) bx1 = x;
                        if (yTop < by0) by0 = yTop; if (yTop > by1) by1 = yTop;
                    }

                if (bx1 < 0) continue;

                string name = r < 3 ? "Level_" + (r * 4 + c + 1).ToString("00") : "Back";

                SpriteRect sr = new SpriteRect();
                sr.name = name;
                sr.spriteID = GUID.Generate();
                sr.rect = new Rect(bx0, H - 1 - by1, bx1 - bx0 + 1, by1 - by0 + 1);
                sr.alignment = SpriteAlignment.Center;
                sr.pivot = new Vector2(0.5f, 0.5f);
                rects.Add(sr);
                pairs.Add(new SpriteNameFileIdPair(sr.name, sr.spriteID));
                sb.AppendLine(name + " " + sr.rect);
            }
        }

        TextureImporter ti = AssetImporter.GetAtPath(Sheet) as TextureImporter;
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Multiple;
        ti.spritePixelsPerUnit = 100f;
        ti.alphaIsTransparency = true;
        ti.mipmapEnabled = false;
        ti.maxTextureSize = 2048;
        ti.SaveAndReimport();

        SpriteDataProviderFactories fac = new SpriteDataProviderFactories();
        fac.Init();
        ISpriteEditorDataProvider dp = fac.GetSpriteEditorDataProviderFromObject(ti);
        dp.InitSpriteEditorDataProvider();
        dp.SetSpriteRects(rects.ToArray());
        dp.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(pairs);
        dp.Apply();
        ti.SaveAndReimport();
        AssetDatabase.Refresh();
        return sb.ToString();
    }
}
