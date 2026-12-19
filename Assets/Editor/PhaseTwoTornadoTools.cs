using System.Collections.Generic;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

// Builds the BERSERKER Tornado Strike sprites from "Phase 2 Tornado Strike Sprite Sheet.png" (background already transparent).
// One animation per row, one sprite per roomy cell -> every sprite can be edited on its own.
// The flying wind crescents are cut out of the little preview picture at the bottom of the sheet.
public static class PhaseTwoTornadoTools
{
    const string Src = "Assets/Bladebound/Player/Skills/Phase 2 Tornado Strike Sprite Sheet.png";
    const string Sheet = "Assets/Bladebound/Player/Knight/Tornado_Phase2_uniform.png";
    const string NormalAsset = "Assets/Bladebound/Player/Skills/TornadoStrike.asset";
    const string BerserkAsset = "Assets/Resources/BerserkerTornadoStrike.asset";
    const int CellW = 360, CellH = 220, AnchorX = 120, FeetY = 14, Cols = 8, XStart = 204;
    const float TargetHeight = 3.53f, FeetBelowPivot = 2.02f;

    static readonly string[] Names = { "windup", "slash", "dissipate", "recover", "wind" };
    static readonly int[][] Bands = { new int[] { 150, 305 }, new int[] { 306, 478 }, new int[] { 650, 790 }, new int[] { 806, 975 } };
    static readonly int[][] Centers = {
        new int[] { 251, 426, 625, 816, 1011 },
        new int[] { 258, 442, 629, 821, 1011, 1210, 1420 },
        new int[] { 281, 466, 652, 843, 1011, 1157, 1273 },
        new int[] { 279, 450, 610, 789 } };
    static readonly int[] KnightCount = { 5, 7, 0, 4 };
    static readonly int[] XMax = { 4096, 4096, 4096, 985 };

    static bool IsHelm(Color32 q)
    {
        if (q.a < 200) return false;
        int mx = Mathf.Max(q.r, Mathf.Max(q.g, q.b)), mn = Mathf.Min(q.r, Mathf.Min(q.g, q.b));
        return mx < 120 && mn > 25 && mx - mn < 45;
    }

    // the flying crescents are cut out cleanly by BerserkerTornadoTools (Tools/Knight/Build Berserker Tornado Strike)
    static Sprite[] LoadWind()
    {
        Dictionary<string, Sprite> d = new Dictionary<string, Sprite>();
        foreach (Object o in AssetDatabase.LoadAllAssetRepresentationsAtPath("Assets/Bladebound/Player/Knight/Tornado_Berserker_uniform.png")) { Sprite s = o as Sprite; if (s != null) d[s.name] = s; }
        return new Sprite[] { d["bt_wind_0"], d["bt_wind_1"], d["bt_wind_2"], d["bt_wind_3"] };
    }

    [MenuItem("Tools/Knight/Build Phase 2 Tornado Strike")]
    public static string Build()
    {
        Texture2D at = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        at.LoadImage(System.IO.File.ReadAllBytes(System.IO.Path.GetFullPath(Src)));
        int W = at.width, H = at.height; Color32[] src = at.GetPixels32(); Object.DestroyImmediate(at);

        List<int>[][] owned = new List<int>[5][];
        for (int row = 0; row < 4; row++)
        {
            int y0 = Bands[row][0], y1 = Bands[row][1], h = y1 - y0 + 1, w = Mathf.Min(W, XMax[row]); int[] cx = Centers[row]; int n = cx.Length;
            bool[] op = new bool[w * h]; int[] lab = new int[w * h];
            for (int y = 0; y < h; y++) for (int x = XStart; x < w; x++)
                {
                    Color32 q0 = src[(H - 1 - (y0 + y)) * W + x];
                    bool navy = (x < 215 || KnightCount[row] == 0) && q0.b > q0.r + 8 && Mathf.Max(q0.r, Mathf.Max(q0.g, q0.b)) < 120;
                    op[y * w + x] = q0.a > 25 && !navy;
                }
            int[] bound = new int[n + 1]; bound[0] = XStart; bound[n] = w;
            for (int i = 1; i < n; i++)
            {
                if (i < KnightCount[row])
                {
                    int mid0 = cx[i] - 60, best0 = mid0; bool found = false;
                    for (int x = cx[i] - 95; x <= cx[i] - 35; x++)
                    {
                        int wc = 0; for (int y = 0; y < h; y++) { Color32 q1 = src[(H - 1 - (y0 + y)) * W + x]; if (q1.a > 25 && q1.r > 230 && q1.g > 200 && q1.b > 200) wc++; }
                        if (wc <= 3) { best0 = Mathf.Min(x + 4, cx[i] - 35); found = true; break; }
                    }
                    bound[i] = found ? best0 : mid0; continue;
                }
                int mid = (cx[i - 1] + cx[i]) / 2, lo = cx[i - 1] + 25, hi = cx[i] - 25, best = mid, bc = int.MaxValue;
                for (int x = lo; x <= hi; x++) { int c = 0; for (int y = 0; y < h; y++) if (op[y * w + x]) c++; if (c < bc || (c == bc && Mathf.Abs(x - mid) < Mathf.Abs(best - mid))) { bc = c; best = x; } }
                bound[i] = best;
            }
            List<int>[] ow = new List<int>[n]; for (int i = 0; i < n; i++) ow[i] = new List<int>();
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
                    for (int i = 0; i < KnightCount[row]; i++) if (Mathf.Abs(x - cx[i]) <= 16) { seeds.Add(i); break; }
                }
                int owner = 0; int cxm = (int)(sumx / px.Count);
                if (seeds.Count == 1) { foreach (int s in seeds) owner = s; }
                else if (seeds.Count == 0)
                {
                    if (KnightCount[row] == 0) { int bd = int.MaxValue; for (int i = 0; i < n; i++) { int d = Mathf.Abs(cxm - cx[i]); if (d < bd) { bd = d; owner = i; } } }
                    else { for (int i = 0; i < n; i++) if (cx[i] <= cxm) owner = i; }
                }
                foreach (int p in px)
                {
                    int x = p % w, y = p / w; int o = owner;
                    if (seeds.Count > 1 || (seeds.Count == 0 && KnightCount[row] == 0)) { o = 0; for (int i = 0; i < n; i++) if (x >= bound[i]) o = i; }
                    ow[o].Add((y0 + y) * 4096 + x);
                }
            }
            owned[row] = ow;
        }

        // ---- the flying crescents, keyed out of the dark preview picture; every frame has soft (feathered) edges ----
        Dictionary<int, Color32>[] windColor = new Dictionary<int, Color32>[3];
        {
            int[][] win = { new int[] { 1108, 1240 }, new int[] { 1212, 1332 }, new int[] { 1300, 1412 } };
            List<int>[] ow = new List<int>[5]; for (int i = 0; i < 5; i++) ow[i] = new List<int>();
            for (int f = 0; f < 3; f++)
            {
                windColor[f] = new Dictionary<int, Color32>(); ow[f] = new List<int>();
                for (int y = 800; y <= 946; y++) for (int x = win[f][0]; x <= win[f][1]; x++)
                {
                    if (x < 1150 && y > 893) continue;      // the knight's sword
                    Color32 q = src[(H - 1 - y) * W + x];
                    float r = q.r, g = q.g, b2 = q.b; float mx2 = Mathf.Max(g, b2), mn = Mathf.Min(r, Mathf.Min(g, b2));
                    float aRed = Mathf.Pow(Mathf.Clamp01((r - mx2 - 15f) / 140f), 0.8f);
                    float aWhite = Mathf.Clamp01((mn - 120f) / 110f);
                    float a = Mathf.Max(aRed, aWhite);
                    float fl = Mathf.SmoothStep(0f, 1f, (x - win[f][0]) / 14f) * (f == 2 ? 1f : Mathf.SmoothStep(0f, 1f, (win[f][1] - x) / 14f));
                    a *= fl; if (a < 0.03f) continue;
                    float k = 1f / Mathf.Max(aRed > aWhite ? aRed : aWhite, 0.5f);
                    Color32 o = new Color32((byte)Mathf.Min(255f, r * k), (byte)Mathf.Min(255f, g * k), (byte)Mathf.Min(255f, b2 * k), (byte)(a * 255f));
                    int key = y * 4096 + x; ow[f].Add(key); windColor[f][key] = o;
                }
            }
            owned[4] = ow;
        }

        int[] rowFeet = new int[4];
        for (int row = 0; row < 4; row++)
        {
            if (KnightCount[row] == 0) continue;
            List<int> fl = new List<int>();
            for (int i = 0; i < KnightCount[row]; i++)
            {
                int f = 0; int cxx = Centers[row][i];
                foreach (int pk in owned[row][i]) { int x = pk % 4096, y = pk / 4096; if (Mathf.Abs(x - cxx) <= 30 && y > f) f = y; }
                fl.Add(f);
            }
            fl.Sort(); rowFeet[row] = fl[fl.Count / 2];
        }
        List<int> hs = new List<int>();
        for (int i = 0; i < 5; i++) { int top = int.MaxValue; foreach (int pk in owned[0][i]) { int x = pk % 4096, y = pk / 4096; if (Mathf.Abs(x - Centers[0][i]) <= 40 && y < top) top = y; } hs.Add(rowFeet[0] - top + 1); }
        hs.Sort(); float bodyH = hs[hs.Count / 2]; float ppu = bodyH / TargetHeight;

        int SW = Cols * CellW, SH = 5 * CellH; Color32[] sheet = new Color32[SW * SH]; List<SpriteRect> rects = new List<SpriteRect>();
        int[] frameCount = { 5, 7, 7, 4, 0 }; List<string> emptyFrames = new List<string>();
        for (int row = 0; row < 5; row++)
            for (int i = 0; i < frameCount[row]; i++)
            {
                List<int> px = owned[row][i]; int oy = (4 - row) * CellH, ox = i * CellW;
                bool knight = row < 4 && i < KnightCount[row];
                int minx = int.MaxValue, maxx = -1, miny = int.MaxValue, maxy = -1;
                foreach (int pk in px) { int x = pk % 4096, y = pk / 4096; if (x < minx) minx = x; if (x > maxx) maxx = x; if (y < miny) miny = y; if (y > maxy) maxy = y; }
                if (px.Count == 0) { emptyFrames.Add(Names[row] + "_" + i); continue; }
                int shiftX = knight ? AnchorX - Centers[row][i] : CellW / 2 - (minx + maxx) / 2;
                foreach (int pk in px)
                {
                    int sx = pk % 4096, sy = pk / 4096; int dx = sx + shiftX, dy;
                    if (knight) dy = FeetY + (rowFeet[row] - sy); else dy = CellH / 2 + ((miny + maxy) / 2 - sy);
                    if (dx < 0 || dx >= CellW || dy < 0 || dy >= CellH) continue;
                    sheet[(oy + dy) * SW + ox + dx] = row == 4 ? windColor[i][pk] : src[(H - 1 - sy) * W + sx];
                }
                SpriteRect sr = new SpriteRect(); sr.name = "p2_" + Names[row] + "_" + i; sr.rect = new Rect(ox, oy, CellW, CellH);
                sr.alignment = SpriteAlignment.Custom;
                sr.pivot = knight ? new Vector2(AnchorX / (float)CellW, (FeetY + FeetBelowPivot * ppu) / CellH) : new Vector2(0.5f, 0.5f);
                sr.spriteID = GUID.Generate(); rects.Add(sr);
            }
        Texture2D t = new Texture2D(SW, SH, TextureFormat.RGBA32, false); t.SetPixels32(sheet);
        System.IO.File.WriteAllBytes(System.IO.Path.GetFullPath(Sheet), t.EncodeToPNG()); Object.DestroyImmediate(t);
        AssetDatabase.ImportAsset(Sheet, ImportAssetOptions.ForceUpdate);
        TextureImporter ti = (TextureImporter)AssetImporter.GetAtPath(Sheet);
        ti.textureType = TextureImporterType.Sprite; ti.spriteImportMode = SpriteImportMode.Multiple; ti.spritePixelsPerUnit = ppu; ti.filterMode = FilterMode.Bilinear;
        ti.mipmapEnabled = false; ti.textureCompression = TextureImporterCompression.Uncompressed; ti.alphaIsTransparency = true; ti.maxTextureSize = 4096;
        ti.SaveAndReimport();
        SpriteDataProviderFactories fac = new SpriteDataProviderFactories(); fac.Init();
        ISpriteEditorDataProvider dp = fac.GetSpriteEditorDataProviderFromObject(ti); dp.InitSpriteEditorDataProvider(); dp.SetSpriteRects(rects.ToArray()); dp.Apply(); ti.SaveAndReimport();

        Dictionary<string, Sprite> all = new Dictionary<string, Sprite>();
        foreach (Object o in AssetDatabase.LoadAllAssetRepresentationsAtPath(Sheet)) { Sprite s = o as Sprite; if (s != null) all[s.name] = s; }
        System.Func<string, int[], Sprite[]> Pick = (n, idx) => { Sprite[] a = new Sprite[idx.Length]; for (int k = 0; k < idx.Length; k++) a[k] = all["p2_" + n + "_" + idx[k]]; return a; };
        TornadoStrikeData normal = AssetDatabase.LoadAssetAtPath<TornadoStrikeData>(NormalAsset);
        TornadoStrikeData bz = AssetDatabase.LoadAssetAtPath<TornadoStrikeData>(BerserkAsset);
        if (bz == null) { bz = ScriptableObject.CreateInstance<TornadoStrikeData>(); AssetDatabase.CreateAsset(bz, BerserkAsset); }
        bz.damage = normal.damage * 2; bz.cooldown = normal.cooldown; bz.invincibleWhileCasting = normal.invincibleWhileCasting;
        bz.windSpeed = normal.windSpeed; bz.windDistance = normal.windDistance; bz.windScale = normal.windScale; bz.spawnForward = normal.spawnForward; bz.windFps = normal.windFps;
        bz.windUpFrameTime = normal.windUpFrameTime; bz.slashFrameTime = normal.slashFrameTime; bz.recoveryFrameTime = normal.recoveryFrameTime; bz.dissipateFrameTime = normal.dissipateFrameTime;
        bz.windUp = Pick("windup", new int[] { 0, 1, 2, 3, 4 });
        bz.slashBody = Pick("slash", new int[] { 0, 2, 4 });
        bz.windFlight = LoadWind(); bz.spawnForward = 3.0f;
        bz.dissipate = Pick("dissipate", new int[] { 0, 1, 2, 3, 4, 5, 6 });
        bz.recovery = Pick("recover", new int[] { 0, 1, 2, 3 });
        EditorUtility.SetDirty(bz); AssetDatabase.SaveAssets();
        return "body height " + bodyH + " ppu " + ppu + " feet " + rowFeet[0] + " empty: " + string.Join(",", emptyFrames.ToArray()) + " damage " + bz.damage;
    }
}
