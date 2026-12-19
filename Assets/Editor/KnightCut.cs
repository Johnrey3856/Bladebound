using System.Collections.Generic;
using UnityEngine;

// Cuts one frame out of the atlas: whole connected pieces (body, cape, sword fx, spear...) go to the
// frame they belong to, so long effects are no longer clipped and neighbouring frames never mix.
public static partial class KnightAtlasTools
{
    static List<Cell> Cut(Color32[] src, int W, int H, bool berserk, out int idleK)
    {
        List<Raw> raws = new List<Raw>();
        List<Row> rowsList = Rows(berserk);
        Dictionary<Fr, List<int>> owned = new Dictionary<Fr, List<int>>();
        Dictionary<Fr, Raw> rawOf = new Dictionary<Fr, Raw>();

        foreach (Row r in rowsList)
        {
            int h = r.y1 - r.y0, w = W; int n = r.f.Count;
            bool[] op = new bool[w * h]; int[] lab = new int[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { Color32 q = src[(H - 1 - (r.y0 + y)) * W + x]; op[y * w + x] = q.a > 25 && !IsPlate(q, r.y0 + y) && !(r.y0 == 718 && x > 600); }
            int[] bound = new int[n + 1]; bound[0] = 0; bound[n] = W;
            for (int i = 1; i < n; i++) bound[i] = Valley(src, W, H, r.f[i - 1].cx, r.f[i].cx, r.y0, r.y1);
            foreach (Fr fr in r.f) owned[fr] = new List<int>();

            int nextLab = 1; Stack<int> st = new Stack<int>();
            for (int s0 = 0; s0 < w * h; s0++)
            {
                if (!op[s0] || lab[s0] != 0) continue;
                List<int> px = new List<int>(); lab[s0] = nextLab; st.Push(s0);
                while (st.Count > 0)
                {
                    int p = st.Pop(); px.Add(p); int ppx = p % w, ppy = p / w;
                    for (int dy = -2; dy <= 2; dy++) for (int dx = -2; dx <= 2; dx++)
                    {
                        int nx = ppx + dx, ny = ppy + dy; if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                        int q = ny * w + nx; if (lab[q] != 0 || !op[q]) continue; lab[q] = nextLab; st.Push(q);
                    }
                }
                nextLab++;
                if (px.Count < 25) continue;

                HashSet<int> seeds = new HashSet<int>(); long sumx = 0;
                foreach (int p in px)
                {
                    int x = p % w, y = p / w; sumx += x;
                    Color32 q = src[(H - 1 - (r.y0 + y)) * W + x];
                    if (!IsHelm(q)) continue;
                    for (int i = 0; i < n; i++) if (Mathf.Abs(x - r.f[i].cx) <= 14) { seeds.Add(i); break; }
                }
                int owner = -1;
                if (seeds.Count == 1) { foreach (int s in seeds) owner = s; }
                else if (seeds.Count == 0)
                {
                    int minY = 99999, maxY = -1, minX = 99999, maxX = -1; foreach (int p in px) { int yy = p / w, xx = p % w; if (yy < minY) minY = yy; if (yy > maxY) maxY = yy; if (xx < minX) minX = xx; if (xx > maxX) maxX = xx; }
                    if (maxY - minY < 5 || maxX - minX > 150) continue;
                    int cxm = (int)(sumx / px.Count); owner = 0;
                    for (int i = 0; i < n; i++) if (r.f[i].cx <= cxm) owner = i;
                    if (Mathf.Abs(r.f[owner].cx - cxm) > 150) continue;
                }
                foreach (int p in px)
                {
                    int x = p % w, y = p / w; int o = owner;
                    if (seeds.Count > 1) { o = 0; for (int i = 0; i < n; i++) if (x >= bound[i]) o = i; }
                    owned[r.f[o]].Add((r.y0 + y) * 4096 + x);
                }
            }

            for (int i = 0; i < n; i++)
            {
                Fr fr = r.f[i]; int cx = fr.cx;
                Cell c = new Cell { name = fr.name };
                int u = fr.name.LastIndexOf('_'); c.group = fr.name.Substring(0, u); c.index = int.Parse(fr.name.Substring(u + 1));
                c.feet = Feet(src, W, H, cx, r.y0, r.y1);
                int sum = 0, cnt = 0;
                foreach (int pk in owned[fr]) { int x = pk % 4096, y = pk / 4096; if (Mathf.Abs(x - cx) <= 28 && IsHelm(src[(H - 1 - y) * W + x])) { sum += y; cnt++; } }
                c.helmY = cnt > 20 ? sum / cnt : -1;
                Raw rw = new Raw { c = c, cx = cx, y0 = r.y0, y1 = r.y1 }; raws.Add(rw); rawOf[fr] = rw;
            }
        }

        List<int> ks = new List<int>();
        foreach (Raw w in raws) if (w.c.group == "idle" && w.c.helmY > 0) ks.Add(w.c.feet - w.c.helmY);
        idleK = Median(ks);
        Dictionary<string, List<int>> hy = new Dictionary<string, List<int>>();
        foreach (Raw w in raws) { if (w.c.helmY < 0) continue; if (!hy.ContainsKey(w.c.group)) hy[w.c.group] = new List<int>(); hy[w.c.group].Add(w.c.helmY); }
        Dictionary<string, List<int>> fy = new Dictionary<string, List<int>>();
        foreach (Raw w in raws) { if (!fy.ContainsKey(w.c.group)) fy[w.c.group] = new List<int>(); fy[w.c.group].Add(w.c.feet); }

        List<Cell> cells = new List<Cell>();
        foreach (Row r in rowsList)
            foreach (Fr fr in r.f)
            {
                Raw w = rawOf[fr]; Cell c = w.c; string g = c.group;
                if (g == "jump" || g == "dead") { }
                else if (g == "tornado" || g == "whirl" || g == "dash" || g == "thrust" || g == "slash" || g == "guard" || g == "heavy" || g == "atk1" || g == "atk2")
                    c.feet = hy.ContainsKey(g) ? Median(hy[g]) + idleK : Median(fy[g]);
                else c.feet = Median(fy[g]);
                foreach (int pk in owned[fr])
                {
                    int sx = pk % 4096, sy = pk / 4096;
                    int dx = AnchorX + (sx - w.cx), dy = FeetY + (c.feet - sy);
                    if (dx < 0 || dx >= CellW || dy < 0 || dy >= CellH) continue;
                    c.px[dy * CellW + dx] = src[(H - 1 - sy) * W + sx];
                }
                cells.Add(c);
            }
        return cells;
    }
}
