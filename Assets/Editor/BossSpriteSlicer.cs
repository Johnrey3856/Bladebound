using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

// Slices the "Boss Sprite" sheets into per-group PNG strips (uniform cells) and imports them as multi-sprite textures.
public static class BossSpriteSlicer
{
    const string Dir = "Assets/Bladebound/Enemies/Final boss/Boss Sprite/";
    const string Out = Dir + "Sliced/";
    const string SA = "Neon Mecha Sprite Sheet on Transparency.png";
    const string SB = "Neon Mecha Boss Attack Sprite Sheet.png";
    const string SC = "Neon Mecha Plasma Attack Sprite Sheet.png";

    static Dictionary<string, Color32[]> cache = new Dictionary<string, Color32[]>();
    const int W = 1536, H = 1024;

    static Color32[] Load(string file)
    {
        Color32[] px;
        if (cache.TryGetValue(file, out px)) return px;
        var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        t.LoadImage(File.ReadAllBytes(Dir + file));
        px = t.GetPixels32();
        UnityEngine.Object.DestroyImmediate(t);
        cache[file] = px;
        return px;
    }

    // Region copy (y measured from top). Returns array w*h with row 0 = top.
    static Color32[] Region(string file, int x0, int y0, int x1, int y1, int[][] clear, int thr)
    {
        var px = Load(file);
        int w = x1 - x0, h = y1 - y0;
        var o = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int sx = x0 + x, sy = y0 + y;
                if (sx < 0 || sy < 0 || sx >= W || sy >= H) continue;
                bool cl = false;
                if (clear != null) foreach (var c in clear) if (sx >= c[0] && sy >= c[1] && sx < c[2] && sy < c[3]) { cl = true; break; }
                if (cl) continue;
                var p = px[(H - 1 - sy) * W + sx];
                if (p.a >= thr) o[y * w + x] = p;
            }
        return o;
    }

    static int[] Label(Color32[] a, int w, int h, int thr, List<int> areas, List<long> sx, List<int> bx0, List<int> bx1, List<int> by0, List<int> by1, out int[] lab)
    {
        lab = new int[w * h];
        areas.Add(0); sx.Add(0); bx0.Add(0); bx1.Add(0); by0.Add(0); by1.Add(0);
        var q = new Queue<int>(); int cnt = 0;
        for (int i = 0; i < w * h; i++)
        {
            if (a[i].a >= thr && lab[i] == 0)
            {
                cnt++; int ar = 0; long s = 0; int mnx = w, mxx = 0, mny = h, mxy = 0;
                lab[i] = cnt; q.Enqueue(i);
                while (q.Count > 0)
                {
                    int c = q.Dequeue(); ar++; int cx = c % w, cy = c / w; s += cx;
                    if (cx < mnx) mnx = cx; if (cx > mxx) mxx = cx; if (cy < mny) mny = cy; if (cy > mxy) mxy = cy;
                    for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
                        {
                            int nx = cx + dx, ny = cy + dy; if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                            int ni = ny * w + nx; if (a[ni].a >= thr && lab[ni] == 0) { lab[ni] = cnt; q.Enqueue(ni); }
                        }
                }
                areas.Add(ar); sx.Add(s); bx0.Add(mnx); bx1.Add(mxx); by0.Add(mny); by1.Add(mxy);
            }
        }
        return null;
    }

    class Frame { public Color32[] px; public int w, h; }

    static Frame Trim(Color32[] src, int w, int h, Func<int, bool> keep)
    {
        int minx = w, maxx = -1, miny = h, maxy = -1;
        for (int i = 0; i < w * h; i++) if (keep(i)) { int cx = i % w, cy = i / w; if (cx < minx) minx = cx; if (cx > maxx) maxx = cx; if (cy < miny) miny = cy; if (cy > maxy) maxy = cy; }
        if (maxx < 0) return new Frame { px = new Color32[1], w = 1, h = 1 };
        int bw = maxx - minx + 1, bh = maxy - miny + 1; var o = new Color32[bw * bh];
        for (int y = 0; y < bh; y++) for (int x = 0; x < bw; x++) { int i = (miny + y) * w + minx + x; if (keep(i)) o[y * bw + x] = src[i]; }
        return new Frame { px = o, w = bw, h = bh };
    }

    static string Compose(string name, List<Frame> fr, bool bottom, int skipTail = 0)
    {
        int n = fr.Count; int cw = 0, ch = 0;
        foreach (var f in fr) { if (f.w > cw) cw = f.w; if (f.h > ch) ch = f.h; }
        cw += 8; ch += 8;
        var tex = new Texture2D(cw * n, ch, TextureFormat.RGBA32, false);
        var clr = new Color32[cw * n * ch];
        for (int i = 0; i < n; i++)
        {
            var f = fr[i]; int ox = i * cw + (cw - f.w) / 2; int oy = bottom ? 4 : (ch - f.h) / 2;
            for (int y = 0; y < f.h; y++) for (int x = 0; x < f.w; x++)
                {
                    var p = f.px[y * f.w + x]; if (p.a == 0) continue;
                    int ty = oy + (f.h - 1 - y); clr[ty * cw * n + ox + x] = p;
                }
        }
        tex.SetPixels32(clr); tex.Apply();
        File.WriteAllBytes(Out + name + ".png", tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        return name + " n=" + n + " cell=" + cw + "x" + ch + "\n";
    }

    // Body frames split by x boundaries (centroid assignment of strong components, then growth of soft edges).
    static string Body(string file, string name, int y0, int y1, int[] xs, int[][] clear)
    {
        int n = xs.Length - 1; int w = W, h = y1 - y0;
        var loc = Region(file, 0, y0, W, y1, clear, 40);
        var areas = new List<int>(); var sx = new List<long>(); var b0 = new List<int>(); var b1 = new List<int>(); var c0 = new List<int>(); var c1 = new List<int>();
        int[] lab; Label(Array.ConvertAll(loc, p => p), w, h, 150, areas, sx, b0, b1, c0, c1, out lab);
        // Label() used thr 150 on a copy of loc (a>=150)
        int big = 0; foreach (var a in areas) if (a > big) big = a;
        var fr = new int[w * h]; for (int i = 0; i < w * h; i++) fr[i] = -1;
        var bq = new Queue<int>();
        for (int i = 0; i < w * h; i++)
        {
            int c = lab[i]; if (c > 0 && areas[c] >= big * 0.02)
            {
                double cx = sx[c] / (double)areas[c]; int f = -1;
                for (int k = 0; k < n; k++) if (cx >= xs[k] && cx < xs[k + 1]) f = k;
                if (f >= 0) { fr[i] = f; bq.Enqueue(i); }
            }
        }
        while (bq.Count > 0)
        {
            int c = bq.Dequeue(); int cx = c % w, cy = c / w;
            for (int d = 0; d < 4; d++)
            {
                int nx = cx + (d == 0 ? 1 : d == 1 ? -1 : 0), ny = cy + (d == 2 ? 1 : d == 3 ? -1 : 0);
                if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue; int ni = ny * w + nx;
                if (fr[ni] < 0 && loc[ni].a >= 40) { fr[ni] = fr[c]; bq.Enqueue(ni); }
            }
        }
        var frames = new List<Frame>();
        for (int f = 0; f < n; f++) { int ff = f; frames.Add(Trim(loc, w, h, i => fr[i] == ff)); }
        return Compose(name, frames, true);
    }

    // Every separate component inside the rect becomes a frame (sorted left to right).
    static string Auto(string file, string name, int x0, int y0, int x1, int y1, int minArea, bool bottom)
    {
        int w = x1 - x0, h = y1 - y0; var loc = Region(file, x0, y0, x1, y1, null, 40);
        var areas = new List<int>(); var sx = new List<long>(); var b0 = new List<int>(); var b1 = new List<int>(); var c0 = new List<int>(); var c1 = new List<int>();
        int[] lab; Label(loc, w, h, 40, areas, sx, b0, b1, c0, c1, out lab);
        var ids = new List<int>(); for (int c = 1; c < areas.Count; c++) if (areas[c] >= minArea) ids.Add(c);
        ids.Sort((a, b) => ((b0[a] + b1[a]).CompareTo(b0[b] + b1[b])));
        var frames = new List<Frame>();
        foreach (var id in ids) { int cc = id; frames.Add(Trim(loc, w, h, i => lab[i] == cc)); }
        return Compose(name, frames, bottom);
    }

    // Each rect becomes a frame; tiny stray components (<2% of the largest) are removed.
    static string Crops(string file, string name, int[][] rects, bool bottom)
    {
        var frames = new List<Frame>();
        foreach (var r in rects)
        {
            int w = r[2] - r[0], h = r[3] - r[1]; var loc = Region(file, r[0], r[1], r[2], r[3], null, 40);
            var areas = new List<int>(); var sx = new List<long>(); var b0 = new List<int>(); var b1 = new List<int>(); var c0 = new List<int>(); var c1 = new List<int>();
            int[] lab; Label(loc, w, h, 40, areas, sx, b0, b1, c0, c1, out lab);
            int big = 0; foreach (var a in areas) if (a > big) big = a;
            frames.Add(Trim(loc, w, h, i => lab[i] > 0 && areas[lab[i]] >= big * 0.02));
        }
        return Compose(name, frames, bottom);
    }

    public static string SliceAll()
    {
        if (!Directory.Exists(Out)) Directory.CreateDirectory(Out);
        string r = "";
        // Sheet B
        r += Body(SB, "DroneDeploy", 30, 242, new[] { 0, 139, 286, 430, 579, 746, 940 }, new[] { new[] { 0, 0, 280, 42 } });
        r += Auto(SB, "DroneIdle", 1020, 38, 1536, 96, 150, false);
        r += Auto(SB, "DroneMid", 1020, 100, 1536, 152, 150, false);
        r += Auto(SB, "DroneDash", 1020, 158, 1536, 222, 150, false);
        r += Body(SB, "Barrage", 395, 578, new[] { 0, 160, 306, 453, 601, 756, 946, 1148 }, new[] { new[] { 0, 380, 270, 412 } });
        r += Crops(SB, "BarrageBolt", new[] { new[] { 320, 588, 400, 630 }, new[] { 398, 588, 465, 630 } }, false);
        r += Body(SB, "Overload", 700, 892, new[] { 0, 147, 296, 430, 560 }, new[] { new[] { 0, 695, 290, 738 } });
        r += Crops(SB, "OverloadPillar", new[] { new[] { 569, 705, 718, 892 }, new[] { 718, 705, 831, 892 }, new[] { 831, 705, 1000, 892 }, new[] { 1000, 705, 1154, 892 }, new[] { 1154, 705, 1283, 892 }, new[] { 1283, 705, 1396, 892 }, new[] { 1396, 705, 1530, 892 } }, true);
        r += Crops(SB, "OverloadRing", new[] { new[] { 24, 890, 142, 1015 }, new[] { 173, 890, 296, 1015 } }, false);
        // Sheet C
        r += Body(SC, "Slash", 8, 272, new[] { 0, 144, 281, 417, 548, 669 }, new[] { new[] { 0, 0, 260, 42 } });
        r += Body(SC, "Cannon", 548, 716, new[] { 0, 144, 286, 422, 553, 687, 823, 959, 1090, 1240 }, new[] { new[] { 0, 500, 260, 545 } });
        r += Crops(SC, "SlashArc", new[] { new[] { 584, 278, 880, 405 }, new[] { 448, 282, 620, 385 } }, false);
        r += Crops(SC, "CannonFx", new[] { new[] { 1113, 742, 1368, 795 }, new[] { 188, 722, 280, 818 } }, false);
        AssetDatabase.Refresh();
        return r;
    }

    // Import a strip as multi-sprite. count = number of cells to register, cellW from width/totalCells.
    public static string Import(string pngName, int totalCells, int count, bool bottom)
    {
        string path = Out + pngName + ".png";
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Sprite; imp.spriteImportMode = SpriteImportMode.Multiple;
        imp.filterMode = FilterMode.Point; imp.spritePixelsPerUnit = 100; imp.mipmapEnabled = false;
        imp.textureCompression = TextureImporterCompression.Uncompressed; imp.alphaIsTransparency = true; imp.maxTextureSize = 8192;
        imp.SaveAndReimport();
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        int cw = tex.width / totalCells, ch = tex.height;
        var f = new SpriteDataProviderFactories(); f.Init();
        var dp = f.GetSpriteEditorDataProviderFromObject(imp); dp.InitSpriteEditorDataProvider();
        var rects = new List<SpriteRect>();
        for (int i = 0; i < count; i++)
        {
            var sr = new SpriteRect(); sr.name = pngName + "_" + i.ToString("00"); sr.rect = new Rect(i * cw, 0, cw, ch);
            sr.alignment = SpriteAlignment.Custom; sr.pivot = new Vector2(0.5f, bottom ? 4f / ch : 0.5f); sr.spriteID = GUID.Generate();
            rects.Add(sr);
        }
        dp.SetSpriteRects(rects.ToArray()); dp.Apply();
        imp.SaveAndReimport();
        return pngName + ": " + count + " sprites " + cw + "x" + ch + "\n";
    }

    public static string ImportAll()
    {
        string r = "";
        r += Import("Idle", 11, 11, true);
        r += Import("Walk", 12, 9, true);
        r += Import("Hurt", 7, 7, true);
        r += Import("Death", 11, 11, true);
        r += Import("DroneDeploy", 6, 6, true);
        r += Import("Barrage", 7, 7, true);
        r += Import("Overload", 4, 4, true);
        r += Import("Slash", 5, 5, true);
        r += Import("Cannon", 9, 9, true);
        r += Import("OverloadPillar", 7, 7, true);
        return r;
    }

    public static string ImportAuto()
    {
        string r = "";
        foreach (var nm in new[] { "DroneIdle", "DroneMid", "DroneDash", "BarrageBolt", "OverloadRing", "SlashArc", "CannonFx" })
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(Out + nm + ".png");
            // count unknown: derive by cell height & width ratio is unreliable; caller passes counts via ImportCount
        }
        return r;
    }
}
