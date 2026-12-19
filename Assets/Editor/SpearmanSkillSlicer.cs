using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

// Slices skill1.png (5 skills) and Guard spear.png into separate sprite strips:
//   Skill<N>_Body  = the player frames (aligned to the standard Spearman pivot)
//   Skill<N>_Fx    = the effect-only frames (crescents, arrows, rings, impacts ...)
//   Guard<Phase>   = guard raise / hold / block / recover
public static class SpearmanSkillSlicer
{
    const string Dir = "Assets/Bladebound/Player/Spearman/";
    const string Out = "Assets/Bladebound/Player/Spearman/Skills/Sprites/";
    const float Ppu = 25f;
    const float PivotAboveFeet = 60f;

    class Frame
    {
        public List<int> xs = new List<int>(), ys = new List<int>();
        public List<Color32> cs = new List<Color32>();
        public float cx, feet;
    }

    static Color32[] sheet; static int W, H;
    static Color32 P(int x, int yt) { return sheet[(H - 1 - yt) * W + x]; }

    static bool Core(Color32 p, bool relaxed)
    {
        int lum = (p.r * 3 + p.g * 6 + p.b) / 10;
        if (!relaxed) return p.a >= 200 && lum < 60 && p.b < 90;
        return p.a >= 60 && lum < 110 && p.b < 150;
    }

    static void Load(string file)
    {
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        tex.LoadImage(File.ReadAllBytes(Dir + file));
        W = tex.width; H = tex.height; sheet = tex.GetPixels32();
    }

    // ---------------------------------------------------------------- skills
    struct Skill
    {
        public int n, y0, y1, bodies;
        public int[] splits;
        public string fxPivot;
        public Skill(int n, int y0, int y1, int bodies, int[] splits, string fxPivot)
        { this.n = n; this.y0 = y0; this.y1 = y1; this.bodies = bodies; this.splits = splits; this.fxPivot = fxPivot; }
    }

    static readonly Skill[] Skills =
    {
        new Skill(1,  45, 228, 6, new[]{8,178,335,470,640,840,950,1125,1210,1378,1520}, "center"),
        new Skill(2, 255, 380, 3, new[]{8,200,452,822,1165,1322,1525}, "center"),
        new Skill(3, 397, 583, 5, new[]{8,210,414,642,890,1160,1313,1520}, "bottom"),
        new Skill(4, 584, 828, 3, new[]{15,168,328,490,742,955,1120,1230,1370,1420,1520}, "bottom"),
        new Skill(5, 845,1001, 3, new[]{8,150,375,560,1058,1228,1358,1525}, "center"),
    };

    public static string Run()
    {
        Directory.CreateDirectory(Out);
        var log = new StringBuilder();

        Load("skill1.png");
        foreach (Skill s in Skills)
        {
            // snap each boundary to the quietest column near it
            int[] b = new int[s.splits.Length];
            for (int i = 0; i < b.Length; i++)
            {
                int x = s.splits[i];
                if (i == 0 || i == b.Length - 1) { b[i] = x; continue; }
                int best = x, bs = int.MaxValue;
                for (int xx = x - 18; xx <= x + 18; xx++)
                {
                    int c = 0;
                    for (int y = s.y0; y <= s.y1; y++) if (P(xx, y).a > 40) c++;
                    int score = c * 100 + Mathf.Abs(xx - x);
                    if (score < bs) { bs = score; best = xx; }
                }
                b[i] = best;
            }

            var bodies = new List<Frame>(); var fx = new List<Frame>();
            for (int i = 0; i + 1 < b.Length; i++)
            {
                Frame f = Grab(b[i], b[i + 1], s.y0, s.y1);
                if (i < s.bodies) { Align(f); bodies.Add(f); } else fx.Add(f);
            }
            log.AppendLine(WriteBody("Skill" + s.n + "_Body", bodies));
            log.AppendLine(WriteFx("Skill" + s.n + "_Fx", fx, s.fxPivot));
        }

        // guard
        Load("Guard spear.png");
        log.AppendLine(Guard("GuardRaise", 46, 294, 7));
        log.AppendLine(Guard("GuardHold", 303, 523, 6));
        log.AppendLine(Guard("GuardBlock", 539, 757, 6));
        log.AppendLine(Guard("GuardRecover", 766, 995, 6));

        AssetDatabase.Refresh();
        return log.ToString();
    }

    static Frame Grab(int xa, int xb, int y0, int y1)
    {
        var f = new Frame();
        for (int y = y0; y <= y1; y++)
            for (int x = xa; x < xb; x++)
            {
                Color32 p = P(x, y);
                if (p.a < 8) continue;
                f.xs.Add(x); f.ys.Add(y); f.cs.Add(p);
            }
        return f;
    }

    static void Align(Frame f)
    {
        for (int pass = 0; pass < 2; pass++)
        {
            bool relaxed = pass == 1;
            var xsCore = new List<int>();
            var rowCount = new Dictionary<int, int>();
            for (int i = 0; i < f.xs.Count; i++)
                if (Core(f.cs[i], relaxed))
                {
                    xsCore.Add(f.xs[i]);
                    int v; rowCount.TryGetValue(f.ys[i], out v); rowCount[f.ys[i]] = v + 1;
                }
            if (xsCore.Count < 40) continue;
            xsCore.Sort();
            int feet = -1;
            foreach (var kv in rowCount) if (kv.Value >= 8 && kv.Key > feet) feet = kv.Key;
            if (feet < 0) continue;
            f.cx = xsCore[xsCore.Count / 2]; f.feet = feet;
            return;
        }
        // fallback: bbox
        int mnx = int.MaxValue, mxx = 0, mxy = 0;
        for (int i = 0; i < f.xs.Count; i++) { mnx = Mathf.Min(mnx, f.xs[i]); mxx = Mathf.Max(mxx, f.xs[i]); mxy = Mathf.Max(mxy, f.ys[i]); }
        f.cx = (mnx + mxx) / 2f; f.feet = mxy;
    }

    // ---------------------------------------------------------------- guard
    static string Guard(string name, int y0, int y1, int count)
    {
        int[] col = new int[W];
        for (int x = 0; x < W; x++)
        {
            int c = 0;
            for (int y = y0; y <= y1; y++) if (Core(P(x, y), false)) c++;
            col[x] = c;
        }
        var cl = new List<int[]>();
        int xx = 0;
        while (xx < W)
        {
            if (col[xx] < 2) { xx++; continue; }
            int s = xx, e = xx, g = 0;
            while (xx < W) { if (col[xx] >= 2) { e = xx; g = 0; } else { g++; if (g > 12) break; } xx++; }
            if (e - s >= 40) cl.Add(new[] { s, e });
        }
        var parts = new int[cl.Count];
        for (int i = 0; i < parts.Length; i++) parts[i] = 1;
        int total = cl.Count, guard = 0;
        while (total < count && guard++ < 20)
        {
            int best = 0; float bw = -1;
            for (int i = 0; i < cl.Count; i++) { float w = (cl[i][1] - cl[i][0]) / (float)parts[i]; if (w > bw) { bw = w; best = i; } }
            parts[best]++; total++;
        }
        var cores = new List<int[]>();
        for (int i = 0; i < cl.Count; i++)
        {
            float w = (cl[i][1] - cl[i][0] + 1) / (float)parts[i];
            for (int k = 0; k < parts[i]; k++) cores.Add(new[] { cl[i][0] + (int)(w * k), cl[i][0] + (int)(w * (k + 1)) - 1 });
        }
        var split = new List<int> { 0 };
        for (int i = 0; i + 1 < cores.Count; i++)
        {
            int a = cores[i][1], b = cores[i + 1][0];
            if (b <= a) { a = (cores[i][0] + cores[i][1]) / 2; b = (cores[i + 1][0] + cores[i + 1][1]) / 2; }
            int mid = (a + b) / 2, bx = mid, bs = int.MaxValue;
            for (int x = a; x <= b; x++)
            {
                int c = 0; for (int y = y0; y <= y1; y++) if (P(x, y).a > 40) c++;
                int score = c * 1000 + Mathf.Abs(x - mid);
                if (score < bs) { bs = score; bx = x; }
            }
            split.Add(bx);
        }
        split.Add(W);
        var frames = new List<Frame>();
        for (int i = 0; i < cores.Count; i++)
        {
            Frame f = Grab(Mathf.Max(split[i], cores[i][0] - 100), Mathf.Min(split[i + 1], cores[i][1] + 150), y0, y1);
            Align(f); frames.Add(f);
        }
        return WriteBody(name, frames) + "  (clusters " + cl.Count + ")";
    }

    // ---------------------------------------------------------------- writers
    static void Finish(string path, int cw, int ch, int n, Func<int, Vector2> pivotFor, string[] names)
    {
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
        for (int i = 0; i < n; i++)
        {
            var sr = new SpriteRect();
            sr.name = names[i];
            sr.rect = new Rect(i * cw, 0, cw, ch);
            sr.alignment = SpriteAlignment.Custom;
            sr.pivot = pivotFor(i);
            sr.spriteID = GUID.Generate();
            rects.Add(sr);
        }
        dp.SetSpriteRects(rects.ToArray()); dp.Apply(); imp.SaveAndReimport();
    }

    static string WriteBody(string name, List<Frame> frames)
    {
        if (frames.Count == 0) return name + ": none";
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
        o.SetPixels32(new Color32[o.width * o.height]);
        for (int fi = 0; fi < frames.Count; fi++)
        {
            Frame f = frames[fi];
            for (int i = 0; i < f.xs.Count; i++)
            {
                int tx = fi * cw + half + Mathf.RoundToInt(f.xs[i] - f.cx);
                int ty = ch - 1 - (up + Mathf.RoundToInt(f.ys[i] - f.feet));
                if (tx < 0 || tx >= o.width || ty < 0 || ty >= ch) continue;
                o.SetPixel(tx, ty, f.cs[i]);
            }
        }
        string path = Out + name + ".png";
        File.WriteAllBytes(path, o.EncodeToPNG());
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var names = new string[frames.Count];
        for (int i = 0; i < names.Length; i++) names[i] = name + "_" + i.ToString("00");
        float py = (down + PivotAboveFeet) / ch;
        Finish(path, cw, ch, frames.Count, i => new Vector2(0.5f, py), names);
        return name + ": " + frames.Count + " frames, cell " + cw + "x" + ch;
    }

    static string WriteFx(string name, List<Frame> frames, string pivotMode)
    {
        if (frames.Count == 0) return name + ": none";
        int cw = 4, ch = 4;
        var boxes = new List<int[]>();
        foreach (Frame f in frames)
        {
            int mnx = int.MaxValue, mxx = 0, mny = int.MaxValue, mxy = 0;
            for (int i = 0; i < f.xs.Count; i++) { mnx = Mathf.Min(mnx, f.xs[i]); mxx = Mathf.Max(mxx, f.xs[i]); mny = Mathf.Min(mny, f.ys[i]); mxy = Mathf.Max(mxy, f.ys[i]); }
            boxes.Add(new[] { mnx, mxx, mny, mxy });
            cw = Mathf.Max(cw, mxx - mnx + 1 + 4); ch = Mathf.Max(ch, mxy - mny + 1 + 4);
        }
        var o = new Texture2D(cw * frames.Count, ch, TextureFormat.RGBA32, false);
        o.SetPixels32(new Color32[o.width * o.height]);
        for (int fi = 0; fi < frames.Count; fi++)
        {
            Frame f = frames[fi]; int[] b = boxes[fi];
            int offX = (cw - (b[1] - b[0] + 1)) / 2;
            int offY = pivotMode == "bottom" ? ch - 2 - (b[3] - b[2] + 1) : (ch - (b[3] - b[2] + 1)) / 2;   // top of the glyph inside the cell
            for (int i = 0; i < f.xs.Count; i++)
            {
                int tx = fi * cw + offX + (f.xs[i] - b[0]);
                int tyTop = offY + (f.ys[i] - b[2]);
                int ty = ch - 1 - tyTop;
                if (tx < 0 || tx >= o.width || ty < 0 || ty >= ch) continue;
                o.SetPixel(tx, ty, f.cs[i]);
            }
        }
        string path = Out + name + ".png";
        File.WriteAllBytes(path, o.EncodeToPNG());
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var names = new string[frames.Count];
        for (int i = 0; i < names.Length; i++) names[i] = name + "_" + i.ToString("00");
        Vector2 pv = pivotMode == "bottom" ? new Vector2(0.5f, 2f / ch) : new Vector2(0.5f, 0.5f);
        Finish(path, cw, ch, frames.Count, i => pv, names);
        return name + ": " + frames.Count + " frames, cell " + cw + "x" + ch + " pivot " + pivotMode;
    }
}
