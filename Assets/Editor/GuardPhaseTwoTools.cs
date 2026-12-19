using System.Collections.Generic;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

// Builds the berserker GUARD sprites from "Guard berserker.png" (background already transparent).
// One animation per row, one sprite per roomy cell -> every sprite can be edited on its own.
public static class GuardPhaseTwoTools
{
    const string Src = "Assets/Bladebound/Player/Guard Phase 2 Sprite Sheet.png";
    const string Sheet = "Assets/Bladebound/Player/Knight/Guard_Phase2_uniform.png";
    const int CellW = 260, CellH = 160, AnchorX = 100, FeetY = 14, Cols = 8;
    const float TargetHeight = 3.53f, FeetBelowPivot = 2.02f;

    static readonly string[] Names = { "idle", "raise", "hold", "block", "return" };
    static readonly int[][] Bands = { new int[] { 163, 312 }, new int[] { 313, 453 }, new int[] { 454, 601 }, new int[] { 602, 756 }, new int[] { 757, 888 } };
    static readonly int[][] Centers = {
        new int[] { 239, 392, 524, 675, 830, 982, 1122, 1265 }, new int[] { 250, 394, 532, 680, 829, 988, 1124, 1281 },
        new int[] { 244, 390, 540, 689, 837, 988, 1136, 1286 }, new int[] { 245, 392, 548, 698, 838, 1000, 1139, 1295 },
        new int[] { 244, 386, 538, 674, 828, 980, 1128, 1291 } };

    static bool IsHelm(Color32 q)
    {
        if (q.a < 200) return false;
        int mx = Mathf.Max(q.r, Mathf.Max(q.g, q.b)), mn = Mathf.Min(q.r, Mathf.Min(q.g, q.b));
        return mx < 120 && mn > 25 && mx - mn < 45;
    }

    [MenuItem("Tools/Knight/Build Phase 2 Guard")]
    public static string Build()
    {
        Texture2D at = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        at.LoadImage(System.IO.File.ReadAllBytes(System.IO.Path.GetFullPath(Src)));
        int W = at.width, H = at.height; Color32[] src = at.GetPixels32(); Object.DestroyImmediate(at);

        Color32[][] cellPx = new Color32[5 * Cols][]; int[] feet = new int[5 * Cols]; int[] ownedCount = new int[5 * Cols];
        for (int row = 0; row < 5; row++)
        {
            int y0 = Bands[row][0], y1 = Bands[row][1], h = y1 - y0, w = W; int[] cx = Centers[row];
            bool[] op = new bool[w * h]; int[] lab = new int[w * h];
            for (int y = 0; y < h; y++) for (int x = 188; x < w; x++) op[y * w + x] = src[(H - 1 - (y0 + y)) * W + x].a > 25;
            int[] bound = new int[Cols + 1]; bound[0] = 188; bound[Cols] = W;
            for (int i = 1; i < Cols; i++)
            {
                int lo = cx[i - 1] + 25, hi = cx[i] - 25, best = (cx[i - 1] + cx[i]) / 2, bc = int.MaxValue;
                for (int x = lo; x <= hi; x++) { int c = 0; for (int y = 0; y < h; y++) if (op[y * w + x]) c++; if (c < bc || (c == bc && Mathf.Abs(x - (cx[i - 1] + cx[i]) / 2) < Mathf.Abs(best - (cx[i - 1] + cx[i]) / 2))) { bc = c; best = x; } }
                bound[i] = best;
            }
            List<int>[] owned = new List<int>[Cols]; for (int i = 0; i < Cols; i++) owned[i] = new List<int>();
            Stack<int> st = new Stack<int>(); int nextLab = 1;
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
                    if (!IsHelm(src[(H - 1 - (y0 + y)) * W + x])) continue;
                    for (int i = 0; i < Cols; i++) if (Mathf.Abs(x - cx[i]) <= 16) { seeds.Add(i); break; }
                }
                int owner = 0;
                if (seeds.Count == 1) { foreach (int s in seeds) owner = s; }
                else if (seeds.Count == 0) { int cxm = (int)(sumx / px.Count); for (int i = 0; i < Cols; i++) if (cx[i] <= cxm) owner = i; }
                foreach (int p in px)
                {
                    int x = p % w, y = p / w; int o = owner;
                    if (seeds.Count > 1) { o = 0; for (int i = 0; i < Cols; i++) if (x >= bound[i]) o = i; }
                    owned[o].Add((y0 + y) * 4096 + x);
                }
            }
            for (int i = 0; i < Cols; i++)
            {
                int idx = row * Cols + i; ownedCount[idx] = owned[i].Count; cellPx[idx] = null;
                int f = y0;
                foreach (int pk in owned[i]) { int x = pk % 4096, y = pk / 4096; if (Mathf.Abs(x - cx[i]) <= 30 && y > f) f = y; }
                feet[idx] = f;
            }
            // keep owned lists for the copy step
            for (int i = 0; i < Cols; i++)
            {
                int idx = row * Cols + i; Color32[] cell = new Color32[CellW * CellH]; cellPx[idx] = cell; tmp[idx] = owned[i];
            }
        }
        int[] rowFeet = new int[5]; for (int rr = 0; rr < 5; rr++) { List<int> fl = new List<int>(); for (int i = 0; i < Cols; i++) fl.Add(feet[rr * Cols + i]); fl.Sort(); rowFeet[rr] = fl[fl.Count / 2]; } int gfeet = rowFeet[0];

        // size: plume top -> feet of the idle frames = the warrior's body height
        List<int> hs = new List<int>();
        for (int i = 0; i < Cols; i++) { int top = int.MaxValue; foreach (int pk in tmp[i]) { int x = pk % 4096, y = pk / 4096; if (Mathf.Abs(x - Centers[0][i]) <= 40 && y < top) top = y; } hs.Add(rowFeet[0] - top + 1); }
        hs.Sort(); float bodyH = hs[hs.Count / 2]; float ppu = bodyH / TargetHeight;

        int SW = Cols * CellW, SH = 5 * CellH; Color32[] sheet = new Color32[SW * SH]; List<SpriteRect> rects = new List<SpriteRect>();
        for (int row = 0; row < 5; row++)
            for (int i = 0; i < Cols; i++)
            {
                int idx = row * Cols + i; int cxx = Centers[row][i];
                int oy = (4 - row) * CellH, ox = i * CellW;
                foreach (int pk in tmp[idx])
                {
                    int sx = pk % 4096, sy = pk / 4096; int dx = AnchorX + (sx - cxx), dy = FeetY + (rowFeet[row] - sy);
                    if (dx < 0 || dx >= CellW || dy < 0 || dy >= CellH) continue;
                    sheet[(oy + dy) * SW + ox + dx] = src[(H - 1 - sy) * W + sx];
                }
                SpriteRect sr = new SpriteRect(); sr.name = "gp_" + Names[row] + "_" + i; sr.rect = new Rect(ox, oy, CellW, CellH);
                sr.alignment = SpriteAlignment.Custom; sr.pivot = new Vector2(AnchorX / (float)CellW, (FeetY + FeetBelowPivot * ppu) / CellH); sr.spriteID = GUID.Generate(); rects.Add(sr);
            }
        Texture2D t = new Texture2D(SW, SH, TextureFormat.RGBA32, false); t.SetPixels32(sheet);
        System.IO.Directory.CreateDirectory(System.IO.Path.GetFullPath("Assets/Bladebound/Player/Knight"));
        System.IO.File.WriteAllBytes(System.IO.Path.GetFullPath(Sheet), t.EncodeToPNG()); Object.DestroyImmediate(t);
        AssetDatabase.ImportAsset(Sheet, ImportAssetOptions.ForceUpdate);
        TextureImporter ti = (TextureImporter)AssetImporter.GetAtPath(Sheet);
        ti.textureType = TextureImporterType.Sprite; ti.spriteImportMode = SpriteImportMode.Multiple; ti.spritePixelsPerUnit = ppu; ti.filterMode = FilterMode.Point;
        ti.mipmapEnabled = false; ti.textureCompression = TextureImporterCompression.Uncompressed; ti.alphaIsTransparency = true; ti.maxTextureSize = 4096;
        ti.SaveAndReimport();
        SpriteDataProviderFactories fac = new SpriteDataProviderFactories(); fac.Init();
        ISpriteEditorDataProvider dp = fac.GetSpriteEditorDataProviderFromObject(ti); dp.InitSpriteEditorDataProvider(); dp.SetSpriteRects(rects.ToArray()); dp.Apply(); ti.SaveAndReimport();

        Dictionary<string, Sprite> all = new Dictionary<string, Sprite>();
        foreach (Object o in AssetDatabase.LoadAllAssetRepresentationsAtPath(Sheet)) { Sprite s = o as Sprite; if (s != null) all[s.name] = s; }
        System.Func<string, Sprite[]> Row = n => { Sprite[] a = new Sprite[Cols]; for (int i = 0; i < Cols; i++) a[i] = all["gp_" + n + "_" + i]; return a; };
        GuardFrames gf = Resources.Load<GuardFrames>("GuardFrames");
        gf.bRaise = Row("raise"); gf.bHold = Row("hold"); gf.bBlock = Row("block"); gf.bRecover = Row("return");
        EditorUtility.SetDirty(gf); AssetDatabase.SaveAssets();
        return "body height " + bodyH + " ppu " + ppu + " feet " + gfeet;
    }

    static Dictionary<int, List<int>> tmp = new Dictionary<int, List<int>>();
}
