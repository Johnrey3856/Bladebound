using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

// =============================================================
// MUSHROOM MONSTER SLICER
//
//   Tools > Mushroom Monsters > Build Sprites
//
// Cuts the frames of the three model sheets (Mawcap, Sporeling,
// Toadstool Brute) into clean, evenly sized cells, every frame
// anchored at the monster's feet, and slices them into sprites
// named  <Prefix>_<row>_<index>  (for example  Maw_idle_0).
// Output: Assets/Bladebound/Enemies/Mushroom/<Name>_uniform.png
// Safe to run again.
// =============================================================

public static class CyberMonsterSlicer
{
    public const string Folder = "Assets/Bladebound/Enemies/Cyber";

    private class Row
    {
        public string name;
        public int y0, y1, x0, x1, count;
        public int[] cuts;
        public float scale = 1f;
        public Row(string n, int y0, int y1, int x0, int x1, int count)
        {
            name = n; this.y0 = y0; this.y1 = y1; this.x0 = x0; this.x1 = x1; this.count = count;
        }
    }

    private class Spec
    {
        public string sheet, prefix, outName;
        public Row[] rows;
        public Spec(string s, string p, string o, params Row[] r) { sheet = s; prefix = p; outName = o; rows = r; }
    }

    private class Frame
    {
        public List<int> labels = new List<int>();
        public List<int> extra = new List<int>();
        public int xa = 0, xb = 100000;     // x range for frames split out of a merged picture
        public int bx0, by0, bw, bh;        // box in the sheet (top-down)
        public Color32[] pix;               // bw*bh, top-down rows
        public float ax, feet;              // anchor inside the box (x, y top-down)
    }

    // shrink a frame (box filter) so frames from different sheets match in size
    private static void Rescale(Frame f, float s)
    {
        int nw = Mathf.Max(1, Mathf.RoundToInt(f.bw * s));
        int nh = Mathf.Max(1, Mathf.RoundToInt(f.bh * s));
        Color32[] np = new Color32[nw * nh];

        for (int y = 0; y < nh; y++)
            for (int x = 0; x < nw; x++)
            {
                int sx0 = Mathf.FloorToInt(x / s), sx1 = Mathf.Max(sx0 + 1, Mathf.FloorToInt((x + 1) / s));
                int sy0 = Mathf.FloorToInt(y / s), sy1 = Mathf.Max(sy0 + 1, Mathf.FloorToInt((y + 1) / s));
                float r = 0, g = 0, b = 0, a = 0; int n = 0;

                for (int yy = sy0; yy < sy1 && yy < f.bh; yy++)
                    for (int xx = sx0; xx < sx1 && xx < f.bw; xx++)
                    {
                        Color32 c = f.pix[yy * f.bw + xx];
                        r += c.r * c.a; g += c.g * c.a; b += c.b * c.a; a += c.a; n++;
                    }

                if (n == 0 || a <= 0f) continue;
                np[y * nw + x] = new Color32((byte)(r / a), (byte)(g / a), (byte)(b / a), (byte)(a / n));
            }

        f.pix = np; f.bw = nw; f.bh = nh; f.ax *= s; f.feet *= s;
    }

    private static Spec[] Specs()
    {
        return new Spec[]
        {
            new Spec("Assets/Bladebound/Enemies/Cyber/CyberCombatDrone_clean.png", "Drn", "CyberDrone_uniform",
                new Row("idle", 55, 185, 5, 750, 6) { cuts = new[] { 138, 259, 378, 502, 628 } },
                new Row("move", 55, 185, 790, 1535, 7) { cuts = new[] { 926, 1025, 1123, 1230, 1334, 1427 } },
                new Row("plasma", 250, 365, 5, 765, 6) { cuts = new[] { 135, 258, 374, 491, 616 } },
                new Row("burst", 250, 365, 765, 1535, 6) { cuts = new[] { 895, 990, 1100, 1203, 1407 } },
                new Row("hit", 435, 550, 820, 1535, 5) { cuts = new[] { 935, 1058, 1180, 1346 } },
                new Row("death", 625, 780, 5, 745, 5) { cuts = new[] { 118, 237, 396, 541 } }),
            new Spec("Assets/Bladebound/Enemies/Cyber Ninja Neon.png", "Nin", "CyberNinja_uniform",
                new Row("idle", 55, 175, 10, 670, 9),
                new Row("run", 60, 175, 720, 1500, 8),
                new Row("slash", 245, 368, 15, 735, 7),
                new Row("double", 245, 368, 760, 1510, 7),
                new Row("dash", 440, 556, 10, 725, 6),
                new Row("hit", 440, 556, 770, 1100, 4),
                new Row("death", 440, 556, 1110, 1530, 4)),
            new Spec("Assets/Bladebound/Enemies/Cyber Overlord Skills.png", "Ovl", "CyberOverlord_uniform",
                new Row("orb", 55, 150, 5, 868, 12) { cuts = new[] { 76, 157, 238, 304, 394, 458, 526, 595, 656, 718, 781 } },
                new Row("slash", 255, 348, 5, 1500, 16) { cuts = new[] { 79, 155, 243, 337, 400, 498, 587, 660, 843, 948, 1055, 1143, 1245, 1335, 1427 } },
                new Row("shock", 455, 540, 5, 446, 7) { cuts = new[] { 75, 134, 192, 246, 306, 371 } },
                new Row("shockend", 455, 540, 1254, 1525, 4) { cuts = new[] { 1320, 1390, 1455 } },
                new Row("rain", 645, 745, 5, 470, 8) { cuts = new[] { 65, 126, 186, 244, 299, 350, 408 } },
                new Row("rainend", 645, 745, 1257, 1520, 4) { cuts = new[] { 1316, 1388, 1454 } },
                new Row("ult", 830, 940, 5, 488, 8) { cuts = new[] { 101, 180, 266, 321, 367, 404, 440 } }),
            new Spec("Assets/Bladebound/Enemies/Cyber Overlord.png", "Ovm", "CyberOverlordMain_uniform",
                new Row("hit", 430, 572, 1186, 1305, 1) { scale = 0.6f },
                new Row("death", 405, 585, 1330, 1505, 1) { scale = 0.5f }),
            new Spec("Assets/Bladebound/Enemies/Cyber Overlord Skills.png", "Fx", "CyberOverlordFx_uniform",
                new Row("orb", 85, 125, 895, 1325, 7) { cuts = new[] { 947, 997, 1058, 1127, 1215, 1278 } },
                new Row("impact", 455, 540, 463, 840, 4) { cuts = new[] { 548, 641, 745 } },
                new Row("wave", 455, 540, 868, 1240, 6) { cuts = new[] { 943, 1010, 1075, 1146, 1190 } },
                new Row("spike", 645, 762, 465, 1240, 10) { cuts = new[] { 543, 620, 698, 776, 817, 894, 971, 1049, 1109 } })
        };
    }

    [MenuItem("Tools/Cyber Monsters/Build Sprites")]
    public static void BuildMenu()
    {
        Debug.Log(BuildAll());
    }

    public static string BuildOverlordOnly()
    {
        System.Text.StringBuilder log = new System.Text.StringBuilder();
        foreach (Spec s in Specs())
            if (s.outName.StartsWith("CyberOverlord"))
                log.AppendLine(Build(s));
        AssetDatabase.Refresh();
        return log.ToString();
    }

    public static string BuildAll()
    {
        System.Text.StringBuilder log = new System.Text.StringBuilder();

        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets/Bladebound/Enemies", "Mushroom");

        foreach (Spec s in Specs())
            log.AppendLine(Build(s));

        AssetDatabase.Refresh();
        return log.ToString();
    }

    private static string Build(Spec spec)
    {
        System.Text.StringBuilder log = new System.Text.StringBuilder();

        Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        tex.LoadImage(File.ReadAllBytes(spec.sheet));
        int W = tex.width, H = tex.height;
        Color32[] raw = tex.GetPixels32();

        // top-down access
        System.Func<int, int, Color32> at = (x, y) => raw[(H - 1 - y) * W + x];

        bool[] m = new bool[W * H];
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
                m[y * W + x] = at(x, y).a >= 90;

        // dilate so the pieces of one picture join up
        bool[] d = new bool[W * H];
        const int R = 4;
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                if (!m[y * W + x]) continue;
                for (int dy = -R; dy <= R; dy++)
                {
                    int yy = y + dy;
                    if (yy < 0 || yy >= H) continue;
                    for (int dx = -R; dx <= R; dx++)
                    {
                        int xx = x + dx;
                        if (xx < 0 || xx >= W) continue;
                        d[yy * W + xx] = true;
                    }
                }
            }

        int[] lab = new int[W * H];
        List<int[]> comps = new List<int[]>();   // id, x0, y0, x1, y1, area
        Queue<int> q = new Queue<int>();
        int nl = 0;

        for (int i = 0; i < W * H; i++)
        {
            if (!d[i] || lab[i] != 0) continue;

            nl++;
            int cx0 = W, cy0 = H, cx1 = 0, cy1 = 0, area = 0;
            lab[i] = nl;
            q.Enqueue(i);

            while (q.Count > 0)
            {
                int j = q.Dequeue();
                int x = j % W, y = j / W;

                if (m[j])
                {
                    area++;
                    if (x < cx0) cx0 = x;
                    if (x > cx1) cx1 = x;
                    if (y < cy0) cy0 = y;
                    if (y > cy1) cy1 = y;
                }

                if (x + 1 < W && d[j + 1] && lab[j + 1] == 0) { lab[j + 1] = nl; q.Enqueue(j + 1); }
                if (x > 0 && d[j - 1] && lab[j - 1] == 0) { lab[j - 1] = nl; q.Enqueue(j - 1); }
                if (y + 1 < H && d[j + W] && lab[j + W] == 0) { lab[j + W] = nl; q.Enqueue(j + W); }
                if (y > 0 && d[j - W] && lab[j - W] == 0) { lab[j - W] = nl; q.Enqueue(j - W); }
            }

            comps.Add(new int[] { nl, cx0, cy0, cx1, cy1, area });
        }

        Dictionary<int, int[]> byId = new Dictionary<int, int[]>();
        foreach (int[] c in comps) byId[c[0]] = c;

        List<List<Frame>> rows = new List<List<Frame>>();

        foreach (Row row in spec.rows)
        {
            List<Frame> frames = new List<Frame>();
            List<int[]> small = new List<int[]>();

            foreach (int[] c in comps)
            {
                int cx = (c[1] + c[3]) / 2, cy = (c[2] + c[4]) / 2;

                if (cx < row.x0 || cx > row.x1 || cy < row.y0 || cy > row.y1)
                    continue;

                if (c[5] >= 300)
                {
                    Frame f = new Frame();
                    f.labels.Add(c[0]);
                    f.xa = c[1];
                    f.xb = c[3] + 1;
                    frames.Add(f);
                }
                else if (c[5] >= 30)
                {
                    small.Add(c);
                }
            }

            frames.Sort((a, b) => a.xa.CompareTo(b.xa));

            if (row.cuts != null)
            {
                frames.Clear();
                List<int> bounds = new List<int>();
                bounds.Add(row.x0);
                foreach (int c0 in row.cuts)
                {
                    int best = c0, bv = int.MaxValue;
                    for (int x = c0 - 12; x <= c0 + 12; x++)
                    {
                        int v = 0;
                        for (int y = row.y0; y < row.y1; y++) if (m[y * W + x]) v++;
                        v = v * 4 + Mathf.Abs(x - c0);
                        if (v < bv) { bv = v; best = x; }
                    }
                    bounds.Add(best);
                }
                bounds.Add(row.x1);
                for (int bi = 0; bi + 1 < bounds.Count; bi++)
                {
                    Frame cf = new Frame();
                    cf.xa = bounds[bi]; cf.xb = bounds[bi + 1];
                    foreach (int[] c in comps)
                    {
                        int cx = (c[1] + c[3]) / 2, cy = (c[2] + c[4]) / 2;
                        if (cx < row.x0 || cx > row.x1 || cy < row.y0 || cy > row.y1) continue;
                        if (c[5] >= 30) cf.labels.Add(c[0]);
                    }
                    frames.Add(cf);
                }
                small.Clear();
            }

            float pitch = (row.x1 - row.x0) / (float)row.count;

            // merged pictures: split the widest one until the count is right
            int guard = 0;
            while (frames.Count < row.count && guard++ < 20)
            {
                int widest = 0;
                for (int i = 1; i < frames.Count; i++)
                    if (frames[i].xb - frames[i].xa > frames[widest].xb - frames[widest].xa)
                        widest = i;

                Frame f = frames[widest];
                int w = f.xb - f.xa;
                int need = row.count - frames.Count;
                int k = Mathf.Clamp(Mathf.RoundToInt(w / pitch), 2, need + 1);

                // column occupancy of this picture
                int[] occ = new int[W];
                for (int y = row.y0 - 40; y < row.y1 + 40 && y < H; y++)
                {
                    if (y < 0) continue;
                    for (int x = f.xa; x < f.xb; x++)
                        if (lab[y * W + x] == f.labels[0] && m[y * W + x]) occ[x]++;
                }

                List<int> cuts = new List<int>();
                cuts.Add(f.xa);

                for (int i = 1; i < k; i++)
                {
                    int target = f.xa + Mathf.RoundToInt(w * i / (float)k);
                    int best = target, bestVal = int.MaxValue;
                    int reach = Mathf.RoundToInt(pitch * 0.3f);

                    for (int x = target - reach; x <= target + reach; x++)
                    {
                        if (x <= cuts[cuts.Count - 1] + 10 || x >= f.xb - 10) continue;
                        int v = occ[x] * 4 + Mathf.Abs(x - target);
                        if (v < bestVal) { bestVal = v; best = x; }
                    }

                    cuts.Add(best);
                }

                cuts.Add(f.xb);
                frames.RemoveAt(widest);

                for (int i = 0; i < k; i++)
                {
                    Frame n = new Frame();
                    n.labels.Add(f.labels[0]);
                    n.xa = cuts[i];
                    n.xb = cuts[i + 1];
                    frames.Insert(widest + i, n);
                }
            }

            // little loose bits (sparks, spores) join the nearest picture
            foreach (int[] c in small)
            {
                int cx = (c[1] + c[3]) / 2;
                Frame near = null;
                int nearDist = 70;

                foreach (Frame f in frames)
                {
                    int dist = cx < f.xa ? f.xa - cx : (cx > f.xb ? cx - f.xb : 0);
                    if (dist < nearDist) { nearDist = dist; near = f; }
                }

                if (near != null)
                    near.extra.Add(c[0]);
            }

            if (frames.Count != row.count)
                log.AppendLine("  WARNING " + spec.prefix + " " + row.name + ": found " + frames.Count + " frames, expected " + row.count);

            // cut each frame out
            foreach (Frame f in frames)
            {
                int minX = W, minY = H, maxX = -1, maxY = -1;
                HashSet<int> ids = new HashSet<int>(f.labels);
                HashSet<int> ex = new HashSet<int>(f.extra);

                int ya = H, yb = 0;
                foreach (int id in f.labels) { ya = Mathf.Min(ya, byId[id][2] - R - 2); yb = Mathf.Max(yb, byId[id][4] + R + 2); }
                foreach (int id in f.extra) { ya = Mathf.Min(ya, byId[id][2] - R - 2); yb = Mathf.Max(yb, byId[id][4] + R + 2); }
                ya = Mathf.Max(0, ya); yb = Mathf.Min(H - 1, yb);

                int xmin = f.xa, xmax = f.xb;
                foreach (int id in f.extra) { xmin = Mathf.Min(xmin, byId[id][1] - R - 2); xmax = Mathf.Max(xmax, byId[id][3] + R + 2); }
                xmin = Mathf.Max(0, xmin - R); xmax = Mathf.Min(W, xmax + R);

                for (int y = Mathf.Max(ya, row.y0); y <= Mathf.Min(yb, row.y1 + 20); y++)
                    for (int x = xmin; x < xmax; x++)
                    {
                        int l = lab[y * W + x];
                        if (l == 0) continue;
                        bool mine = (ids.Contains(l) && x >= f.xa && x < f.xb) || ex.Contains(l);
                        if (!mine || at(x, y).a == 0) continue;
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }

                if (maxX < 0) { f.bw = 1; f.bh = 1; f.pix = new Color32[1]; f.bx0 = 0; f.by0 = 0; continue; }

                f.bx0 = minX; f.by0 = minY; f.bw = maxX - minX + 1; f.bh = maxY - minY + 1;
                f.pix = new Color32[f.bw * f.bh];

                int bx0 = W, bx1 = -1, by1 = -1;
                int dx0 = W, dx1 = -1, dy1 = -1, dn = 0;

                for (int y = minY; y <= maxY; y++)
                    for (int x = minX; x <= maxX; x++)
                    {
                        int l = lab[y * W + x];
                        bool mine = l != 0 && ((ids.Contains(l) && x >= f.xa && x < f.xb) || ex.Contains(l));
                        if (!mine) continue;
                        Color32 c = at(x, y);
                        f.pix[(y - minY) * f.bw + (x - minX)] = c;

                        if (c.a >= 200 && Mathf.Max(c.r, Mathf.Max(c.g, c.b)) < 150)
                        {
                            dn++;
                            if (x < dx0) dx0 = x;
                            if (x > dx1) dx1 = x;
                            if (y > dy1) dy1 = y;
                        }

                        if (c.a >= 200)
                        {
                            if (x < bx0) bx0 = x;
                            if (x > bx1) bx1 = x;
                            if (y > by1) by1 = y;
                        }
                    }

                if (dn >= 150) { bx0 = dx0; bx1 = dx1; by1 = dy1; }
                if (bx1 < 0) { bx0 = minX; bx1 = maxX; by1 = maxY; }

                f.ax = (bx0 + bx1) * 0.5f - minX;
                f.feet = by1 - minY;

                if (Mathf.Abs(row.scale - 1f) > 0.001f)
                    Rescale(f, row.scale);
            }

            rows.Add(frames);
        }

        // ----- uniform cells -----
        float left = 0, right = 0, up = 0, down = 0;

        foreach (List<Frame> r in rows)
            foreach (Frame f in r)
            {
                left = Mathf.Max(left, f.ax);
                right = Mathf.Max(right, f.bw - f.ax);
                up = Mathf.Max(up, f.feet + 1);
                down = Mathf.Max(down, f.bh - 1 - f.feet);
            }

        int half = Mathf.CeilToInt(Mathf.Max(left, right)) + 4;
        int cellW = half * 2;
        int feetMargin = Mathf.Max(8, Mathf.CeilToInt(down) + 3);
        int cellH = Mathf.CeilToInt(up) + feetMargin + 4;

        int cols = 0;
        foreach (List<Frame> r in rows) cols = Mathf.Max(cols, r.Count);

        int sheetW = cols * cellW, sheetH = rows.Count * cellH;
        Color32[] outPix = new Color32[sheetW * sheetH];

        for (int ri = 0; ri < rows.Count; ri++)
            for (int fi = 0; fi < rows[ri].Count; fi++)
            {
                Frame f = rows[ri][fi];
                int ox = fi * cellW;
                int oyBottom = (rows.Count - 1 - ri) * cellH;   // row 0 on top

                for (int y = 0; y < f.bh; y++)
                    for (int x = 0; x < f.bw; x++)
                    {
                        Color32 c = f.pix[y * f.bw + x];
                        if (c.a == 0) continue;

                        int dx = ox + half + (x - Mathf.RoundToInt(f.ax));
                        int dyUp = Mathf.RoundToInt(f.feet - y);            // above the feet line
                        int dy = oyBottom + feetMargin + dyUp;

                        if (dx < ox || dx >= ox + cellW || dy < oyBottom || dy >= oyBottom + cellH) continue;

                        outPix[dy * sheetW + dx] = c;
                    }
            }

        Texture2D outTex = new Texture2D(sheetW, sheetH, TextureFormat.RGBA32, false);
        outTex.SetPixels32(outPix);
        outTex.Apply();

        string path = Folder + "/" + spec.outName + ".png";
        File.WriteAllBytes(path, outTex.EncodeToPNG());
        Object.DestroyImmediate(outTex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

        TextureImporter ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Multiple;
        ti.spritePixelsPerUnit = 100f;
        ti.filterMode = FilterMode.Point;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.maxTextureSize = 8192;
        ti.SaveAndReimport();

        // sprite rectangles, pivot at the feet
        ISpriteEditorDataProvider provider = (ISpriteEditorDataProvider)new SpriteDataProviderFactories().GetSpriteEditorDataProviderFromObject(ti);
        provider.InitSpriteEditorDataProvider();

        List<SpriteRect> rects = new List<SpriteRect>();
        string[] names = new string[rows.Count];

        for (int ri = 0; ri < rows.Count; ri++)
        {
            names[ri] = spec.rows[ri].name + "=" + rows[ri].Count;

            for (int fi = 0; fi < rows[ri].Count; fi++)
            {
                SpriteRect sr = new SpriteRect();
                sr.name = spec.prefix + "_" + spec.rows[ri].name + "_" + fi;
                sr.spriteID = GUID.Generate();
                sr.rect = new Rect(fi * cellW, (rows.Count - 1 - ri) * cellH, cellW, cellH);
                sr.alignment = SpriteAlignment.Custom;
                sr.pivot = new Vector2(0.5f, feetMargin / (float)cellH);
                rects.Add(sr);
            }
        }

        provider.SetSpriteRects(rects.ToArray());
        provider.Apply();
        ti.SaveAndReimport();

        log.AppendLine(spec.outName + ": cell " + cellW + "x" + cellH + ", sheet " + sheetW + "x" + sheetH + ", feet at " + feetMargin + "px, rows " + string.Join(", ", names));
        return log.ToString();
    }
}
