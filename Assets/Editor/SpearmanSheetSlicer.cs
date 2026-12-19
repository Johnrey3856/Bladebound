using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

// Slices "Blue Spearman Animation Sprite Sheet.png" into one multi-sprite strip per animation.
public static class SpearmanSheetSlicer
{
    const string Sheet = "Assets/Bladebound/Player/Spearman/Blue Spearman Animation Sprite Sheet.png";
    const string Out = "Assets/Bladebound/Player/Spearman/Sprites/";
    const float Ppu = 25f;
    const float PivotAboveFeet = 60f;   // body centre sits this many px above the feet (matches the Warrior pivot)

    class Frame
    {
        public List<int> xs = new List<int>(), ys = new List<int>();
        public List<Color32> cs = new List<Color32>();
        public float cx, feet, coreCx, coreCy;
        public bool ok;
    }

    static Color32[] sheet;
    static int W, H;

    static Color32 P(int x, int yt) { return sheet[(H - 1 - yt) * W + x]; }
    static bool IsCore(Color32 p)
    {
        if (p.a < 200) return false;
        int lum = (p.r * 3 + p.g * 6 + p.b) / 10;
        return lum < 60 && p.b < 90;
    }

    struct Row { public string name; public int y0, y1, count; public Row(string n, int a, int b, int c) { name = n; y0 = a; y1 = b; count = c; } }

    static readonly Row[] Rows =
    {
        new Row("Idle", 30, 132, 4), new Row("Walk", 143, 239, 8), new Row("Run", 254, 347, 8),
        new Row("SlashRaw", 362, 473, 6), new Row("Thrust", 480, 578, 7), new Row("Whirl", 590, 697, 6),
        new Row("Dash", 708, 794, 5), new Row("TakeOff", 803, 906, 4), new Row("Air", 912, 1015, 4),
        new Row("DoubleJump", 1017, 1121, 5), new Row("Land", 1122, 1211, 5), new Row("Hurt", 1222, 1314, 5),
        new Row("Dead", 1316, 1395, 6),
    };

    public static string Run()
    {
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        tex.LoadImage(File.ReadAllBytes(Sheet));
        W = tex.width; H = tex.height; sheet = tex.GetPixels32();
        Directory.CreateDirectory(Out);

        var log = new StringBuilder();
        var all = new Dictionary<string, List<Frame>>();
        foreach (Row r in Rows) all[r.name] = SliceRow(r, log);

        // Attack 1 (slash): bodies 0,1 + three swing frames drawn on top of a body + last body
        var raw = all["SlashRaw"];
        var slash = new List<Frame>();
        if (raw.Count >= 6)
        {
            slash.Add(raw[0]); slash.Add(raw[1]);
            for (int i = 2; i <= 4; i++) slash.Add(Composite(raw[1], raw[i]));
            slash.Add(raw[5]);
        }
        all["Slash"] = slash;

        foreach (var kv in all)
        {
            if (kv.Key == "SlashRaw") continue;
            log.AppendLine(Write(kv.Key, kv.Value));
        }
        AssetDatabase.Refresh();
        return log.ToString();
    }

    // ---------- slicing ----------
    static List<Frame> SliceRow(Row r, StringBuilder log)
    {
        int[] col = new int[W];
        int[] alpha = new int[W];
        for (int x = 128; x < W; x++)
        {
            int c = 0, a = 0;
            for (int y = r.y0; y <= r.y1; y++)
            {
                Color32 p = P(x, y);
                if (p.a > 40) a++;
                if (IsCore(p)) c++;
            }
            col[x] = c; alpha[x] = a;
        }

        var cl = new List<int[]>();
        int xx = 128;
        while (xx < W)
        {
            if (col[xx] < 2) { xx++; continue; }
            int s = xx, e = xx, g = 0;
            while (xx < W)
            {
                if (col[xx] >= 2) { e = xx; g = 0; } else { g++; if (g > 12) break; }
                xx++;
            }
            if (e - s >= 14) cl.Add(new[] { s, e });
        }

        // split merged clusters until we have the expected count
        var parts = new int[cl.Count];
        for (int i = 0; i < parts.Length; i++) parts[i] = 1;
        int total = cl.Count;
        int guard = 0;
        while (total < r.count && guard++ < 20)
        {
            int best = 0; float bw = -1;
            for (int i = 0; i < cl.Count; i++)
            {
                float w = (cl[i][1] - cl[i][0]) / (float)parts[i];
                if (w > bw) { bw = w; best = i; }
            }
            parts[best]++; total++;
        }
        var cores = new List<int[]>();
        for (int i = 0; i < cl.Count; i++)
        {
            float w = (cl[i][1] - cl[i][0] + 1) / (float)parts[i];
            for (int k = 0; k < parts[i]; k++)
                cores.Add(new[] { cl[i][0] + (int)(w * k), cl[i][0] + (int)(w * (k + 1)) - 1 });
        }
        log.AppendLine(r.name + ": clusters " + cl.Count + " -> frames " + cores.Count + " (expected " + r.count + ")");

        // split columns = quietest column between neighbouring cores
        var split = new List<int>();
        split.Add(128);
        for (int i = 0; i + 1 < cores.Count; i++)
        {
            int a = cores[i][1], b = cores[i + 1][0];
            if (b <= a) { a = (cores[i][0] + cores[i][1]) / 2; b = (cores[i + 1][0] + cores[i + 1][1]) / 2; }
            int mid = (a + b) / 2, bestX = mid, bestScore = int.MaxValue;
            for (int x = a; x <= b; x++)
            {
                int score = alpha[x] * 1000 + Mathf.Abs(x - mid);
                if (score < bestScore) { bestScore = score; bestX = x; }
            }
            split.Add(bestX);
        }
        split.Add(W);

        var frames = new List<Frame>();
        for (int i = 0; i < cores.Count; i++)
            frames.Add(BuildFrame(r, split[i], split[i + 1], cores[i]));
        return frames;
    }

    static Frame BuildFrame(Row r, int xa, int xb, int[] core)
    {
        xa = Mathf.Max(xa, core[0] - (r.name == "SlashRaw" ? 35 : 100));
        xb = Mathf.Min(xb, core[1] + (r.name == "Hurt" ? 100 : 150));
        int w = xb - xa, h = r.y1 - r.y0 + 1;
        int[] lab = new int[w * h];
        var f = new Frame();
        int n = 0;
        var keep = new List<int>();
        for (int s = 0; s < w * h; s++)
        {
            int sx = s % w, sy = s / w;
            if (lab[s] != 0 || P(xa + sx, r.y0 + sy).a < 8) continue;
            n++;
            var st = new Stack<int>(); st.Push(s); lab[s] = n;
            bool edge = false, hasCore = false, top = false; int cnt = 0;
            var members = new List<int>();
            while (st.Count > 0)
            {
                int i = st.Pop(); members.Add(i); cnt++;
                int x = i % w, y = i / w;
                if (x == 0 || x == w - 1) edge = true;
                if (y == 0) top = true;
                if (IsCore(P(xa + x, r.y0 + y))) hasCore = true;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = x + dx, ny = y + dy;
                        if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                        int j = ny * w + nx;
                        if (lab[j] == 0 && P(xa + nx, r.y0 + ny).a >= 8) { lab[j] = n; st.Push(j); }
                    }
            }
            if (edge && !hasCore) continue;      // fragment of a neighbouring frame
            if (cnt < 40 || (top && cnt < 300) || (!hasCore && top && cnt < 600)) continue;   // specks / bits of the row above
            if (cnt < 6) continue;
            keep.AddRange(members);
        }

        double sumX = 0, sumY = 0; int cc = 0; int feet = -1;
        var rowCore = new Dictionary<int, int>();
        foreach (int i in keep)
        {
            int x = xa + i % w, y = r.y0 + i / w;
            Color32 p = P(x, y);
            f.xs.Add(x); f.ys.Add(y); f.cs.Add(p);
            if (IsCore(p))
            {
                sumX += x; sumY += y; cc++;
                int v; rowCore.TryGetValue(y, out v); rowCore[y] = v + 1;
            }
        }
        foreach (var kv in rowCore) if (kv.Value >= 3 && kv.Key > feet) feet = kv.Key;
        if (cc > 0 && feet >= 0)
        {
            f.coreCx = (float)(sumX / cc); f.coreCy = (float)(sumY / cc);
            f.cx = Mathf.Round(f.coreCx); f.feet = feet; f.ok = true;
        }
        else
        {
            f.cx = (core[0] + core[1]) / 2f; f.feet = r.y1; f.coreCx = f.cx; f.coreCy = r.y1 - 40;
        }
        return f;
    }

    static Frame Composite(Frame body, Frame swing)
    {
        var d = new Dictionary<int, Color32>();
        for (int i = 0; i < body.xs.Count; i++) d[(body.ys[i] << 16) | body.xs[i]] = body.cs[i];
        int dx = Mathf.RoundToInt(body.coreCx - swing.coreCx), dy = Mathf.RoundToInt(body.coreCy - swing.coreCy);
        for (int i = 0; i < swing.xs.Count; i++)
        {
            int x = swing.xs[i] + dx, y = swing.ys[i] + dy; int k = (y << 16) | x;
            Color32 s = swing.cs[i];
            { int lum = (s.r * 3 + s.g * 6 + s.b) / 10; if (!(s.b >= 170 && lum >= 88)) continue; }   // keep only the bright slash arc
            Color32 b;
            if (s.a >= 250 || !d.TryGetValue(k, out b)) { d[k] = s; continue; }
            float a = s.a / 255f;
            d[k] = new Color32((byte)(b.r + (s.r - b.r) * a), (byte)(b.g + (s.g - b.g) * a), (byte)(b.b + (s.b - b.b) * a), (byte)Mathf.Max(b.a, s.a));
        }
        var f = new Frame { cx = body.cx, feet = body.feet, coreCx = body.coreCx, coreCy = body.coreCy, ok = true };
        foreach (var kv in d) { f.xs.Add(kv.Key & 0xFFFF); f.ys.Add(kv.Key >> 16); f.cs.Add(kv.Value); }
        return f;
    }

    // ---------- output ----------
    static string Write(string name, List<Frame> frames)
    {
        if (frames.Count == 0) return name + ": no frames";
        int half = 4, up = 4, down = 4;
        foreach (Frame f in frames)
            for (int i = 0; i < f.xs.Count; i++)
            {
                half = Mathf.Max(half, Mathf.Abs(Mathf.RoundToInt(f.xs[i] - f.cx)) + 2);
                up = Mathf.Max(up, Mathf.RoundToInt(f.feet - f.ys[i]) + 2);
                down = Mathf.Max(down, Mathf.RoundToInt(f.ys[i] - f.feet) + 2);
            }
        int cw = half * 2, ch = up + down;
        var o = new Texture2D(cw * frames.Count, ch, TextureFormat.RGBA32, false);
        var clear = new Color32[o.width * o.height];
        o.SetPixels32(clear);
        for (int fi = 0; fi < frames.Count; fi++)
        {
            Frame f = frames[fi];
            for (int i = 0; i < f.xs.Count; i++)
            {
                int tx = fi * cw + half + Mathf.RoundToInt(f.xs[i] - f.cx);
                int tyTop = up + Mathf.RoundToInt(f.ys[i] - f.feet);
                int ty = ch - 1 - tyTop;
                if (tx < 0 || tx >= o.width || ty < 0 || ty >= ch) continue;
                o.SetPixel(tx, ty, f.cs[i]);
            }
        }
        string path = Out + name + ".png";
        File.WriteAllBytes(path, o.EncodeToPNG());
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Multiple;
        imp.spritePixelsPerUnit = Ppu;
        imp.filterMode = FilterMode.Point;
        imp.mipmapEnabled = false;
        imp.alphaIsTransparency = true;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.maxTextureSize = 4096;
        imp.SaveAndReimport();

        var fac = new SpriteDataProviderFactories(); fac.Init();
        var dp = fac.GetSpriteEditorDataProviderFromObject(imp); dp.InitSpriteEditorDataProvider();
        var rects = new List<SpriteRect>();
        float py = (down + PivotAboveFeet) / ch;
        for (int i = 0; i < frames.Count; i++)
        {
            var sr = new SpriteRect();
            sr.name = name + "_" + i.ToString("00");
            sr.rect = new Rect(i * cw, 0, cw, ch);
            sr.alignment = SpriteAlignment.Custom;
            sr.pivot = new Vector2(0.5f, py);
            sr.spriteID = GUID.Generate();
            rects.Add(sr);
        }
        dp.SetSpriteRects(rects.ToArray()); dp.Apply(); imp.SaveAndReimport();
        string ext = ""; foreach (Frame f in frames) { int mn = 9999, mx = -9999; for (int i = 0; i < f.xs.Count; i++) { mn = Mathf.Min(mn, Mathf.RoundToInt(f.xs[i] - f.cx)); mx = Mathf.Max(mx, Mathf.RoundToInt(f.xs[i] - f.cx)); } ext += "[" + mn + "," + mx + "]"; }
        return name + ext + ": " + frames.Count + " frames, cell " + cw + "x" + ch + " feetFromBottom " + down;
    }
}
