using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;

// Rebuilds ALL player animations (normal, guard, tornado strike, berserker) from "Blade Warrior.png".
// Every animation sits on its own row and every sprite in its own roomy cell, so a sprite can be
// edited in the Sprite Editor without touching the next one.
public static partial class KnightAtlasTools
{
    const string Atlas = "Assets/Bladebound/Player/Blade Warrior.png";
    const string Dir = "Assets/Bladebound/Player/Knight";
    const string NormalSheet = Dir + "/Knight_Normal.png";
    const string BerserkSheet = Dir + "/Knight_Berserker.png";
    const string FxSheet = Dir + "/Knight_Effects.png";
    const string ClipDir = "Assets/Bladebound/Player/Berserker/Clips";
    const string OverridePath = "Assets/Resources/BerserkerOverride.overrideController";
    const string BaseCtrl = "Assets/animation/Warrior Animation/Player.controller";
    const int CellW = 240, CellH = 140, AnchorX = 90, FeetY = 14;
    const float TargetIdleHeight = 3.53f, FeetBelowPivot = 2.1f;

    class Fr { public string name; public int cx; }
    class Row { public int y0, y1; public List<Fr> f = new List<Fr>(); }

    static void Add(Row r, string prefix, params int[] cx)
    {
        for (int i = 0; i < cx.Length; i++) r.f.Add(new Fr { name = prefix + "_" + i, cx = cx[i] });
    }

    static List<Row> Rows(bool berserk)
    {
        List<Row> l = new List<Row>();
        if (!berserk)
        {
            Row a = new Row { y0 = 66, y1 = 160 };
            Add(a, "idle", 54, 122, 183, 242, 307, 366, 423); Add(a, "run", 491, 549, 608, 667, 721, 779, 838, 892);
            Add(a, "jump", 973, 1034, 1092, 1144); Add(a, "dash", 1237, 1329, 1406, 1488);
            Row b = new Row { y0 = 198, y1 = 285 };
            Add(b, "atk1", 55, 149, 218); Add(b, "atk2", 319, 381, 442); Add(b, "heavy", 527, 598, 681, 755, 823);
            Add(b, "hurt", 957, 1017); Add(b, "dead", 1104, 1183, 1284, 1362, 1425, 1497);
            Row c = new Row { y0 = 322, y1 = 410 };
            Add(c, "guard", 60, 150, 221, 302, 369, 431, 504); Add(c, "tornado", 609, 740, 898, 1062, 1231);
            l.Add(a); l.Add(b); l.Add(c);
        }
        else
        {
            Row a = new Row { y0 = 488, y1 = 575 };
            Add(a, "idle", 60, 120, 176, 225, 277, 326, 374, 427); Add(a, "run", 510, 576, 629, 681, 730, 779, 827, 876);
            Add(a, "jump", 956, 1007, 1056, 1107); Add(a, "dash", 1189, 1252, 1313, 1373, 1435, 1495);
            Row b = new Row { y0 = 603, y1 = 680 };
            Add(b, "slash", 61, 137, 195, 251, 310, 366, 419, 473); Add(b, "thrust", 560, 634, 692, 750, 805, 867);
            Add(b, "whirl", 1002, 1084, 1160, 1240, 1321, 1406, 1483);
            Row c = new Row { y0 = 718, y1 = 800 };
            Add(c, "hurt", 49, 98, 146, 196, 250); Add(c, "dead", 345, 403, 464, 513, 560);
            l.Add(a); l.Add(b); l.Add(c);
        }
        return l;
    }

    class Cell { public string name, group; public int index; public Color32[] px = new Color32[CellW * CellH]; public int feet; public int helmY; }

    static int[][] Plates = new int[][] { new int[] { 50, 76 }, new int[] { 175, 202 }, new int[] { 292, 318 }, new int[] { 462, 490 }, new int[] { 573, 601 }, new int[] { 687, 715 } };
    // inside a label band only the red plume survives; everything else there is the label plate
    static bool IsPlate(Color32 q, int y)
    {
        foreach (int[] pl in Plates) if (y >= pl[0] && y < pl[1]) return !(q.r > q.g + 40 && q.r > q.b + 40);
        return false;
    }

    static bool IsHelm(Color32 q)
    {
        if (q.a < 200) return false;
        int mx = Mathf.Max(q.r, Mathf.Max(q.g, q.b)), mn = Mathf.Min(q.r, Mathf.Min(q.g, q.b));
        return mx < 120 && mn > 28 && mx - mn < 40;
    }

    static int Feet(Color32[] src, int W, int H, int cx, int y0, int y1)
    {
        for (int sy = y1 - 1; sy >= y0; sy--)
        {
            int c = 0;
            for (int x = cx - 24; x <= cx + 24; x++) { if (x < 0 || x >= W) continue; if (src[(H - 1 - sy) * W + x].a > 180) c++; }
            if (c >= 2) return sy;
        }
        return y1 - 1;
    }

    static bool FxPx(Color32 q) { return q.a > 120 && Mathf.Max(q.r, Mathf.Max(q.g, q.b)) > 190; }

    // the emptiest column between two neighbouring frames = where one sprite ends and the next begins
    static int Valley(Color32[] src, int W, int H, int a, int b, int y0, int y1)
    {
        int lo = a + 16, hi = b - 16; if (hi <= lo) return (a + b) / 2; int mid = (a + b) / 2, best = mid, bc = int.MaxValue;
        for (int x = lo; x <= hi && x < W; x++)
        {
            int c = 0; for (int y = y0; y < y1; y++) { Color32 q = src[(H - 1 - y) * W + x]; if (q.a > 25 && !IsPlate(q, y)) c++; }
            if (c < bc || (c == bc && Mathf.Abs(x - mid) < Mathf.Abs(best - mid))) { bc = c; best = x; }
        }
        return best;
    }

    static int Median(List<int> l) { List<int> c = new List<int>(l); c.Sort(); return c[c.Count / 2]; }

    // keeps only the pixels that belong to this frame (connected to the body), so neighbours never leak in
    static bool[] Own(Color32[] src, int W, int H, int cx, int left, int right, int y0, int y1)
    {
        int w = right - left, h = y1 - y0; bool[] keep = new bool[w * h]; bool[] op = new bool[w * h];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) op[y * w + x] = src[(H - 1 - (y0 + y)) * W + left + x].a > 25 && !IsPlate(src[(H - 1 - (y0 + y)) * W + left + x], y0 + y);
        Stack<int> st = new Stack<int>();
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            if (op[y * w + x] && Mathf.Abs(left + x - cx) <= 14 && IsHelm(src[(H - 1 - (y0 + y)) * W + left + x])) { keep[y * w + x] = true; st.Push(y * w + x); }
        while (st.Count > 0)
        {
            int p = st.Pop(); int px = p % w, py = p / w;
            for (int dy = -3; dy <= 3; dy++) for (int dx = -3; dx <= 3; dx++)
            {
                int nx = px + dx, ny = py + dy; if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                int n = ny * w + nx; if (keep[n] || !op[n]) continue; keep[n] = true; st.Push(n);
            }
        }
        return keep;
    }

    class Raw { public Cell c; public int cx, left, right, y0, y1; }

    static List<Cell> CutOld(Color32[] src, int W, int H, bool berserk, out int idleK)
    {
        List<Raw> raws = new List<Raw>();
        foreach (Row r in Rows(berserk))
            for (int i = 0; i < r.f.Count; i++)
            {
                Fr fr = r.f[i]; int cx = fr.cx;
                int left = i > 0 ? Valley(src, W, H, r.f[i - 1].cx, cx, r.y0, r.y1) : cx - AnchorX;
                int right = i < r.f.Count - 1 ? Valley(src, W, H, cx, r.f[i + 1].cx, r.y0, r.y1) : cx + (CellW - AnchorX);
                left = Mathf.Max(Mathf.Max(left, cx - AnchorX), 0); right = Mathf.Min(Mathf.Min(right, cx + (CellW - AnchorX)), W);
                Cell c = new Cell { name = fr.name };
                int u = fr.name.LastIndexOf('_'); c.group = fr.name.Substring(0, u); c.index = int.Parse(fr.name.Substring(u + 1));
                c.feet = Feet(src, W, H, cx, r.y0, r.y1);
                int sum = 0, n = 0;
                for (int y = r.y0; y < r.y1; y++) for (int x = cx - 28; x <= cx + 28; x++) if (x >= 0 && x < W && IsHelm(src[(H - 1 - y) * W + x]) && !IsPlate(src[(H - 1 - y) * W + x], y)) { sum += y; n++; }
                c.helmY = n > 20 ? sum / n : -1;
                raws.Add(new Raw { c = c, cx = cx, left = left, right = right, y0 = r.y0, y1 = r.y1 });
            }

        List<int> ks = new List<int>();
        foreach (Raw w in raws) if (w.c.group == "idle" && w.c.helmY > 0) ks.Add(w.c.feet - w.c.helmY);
        idleK = Median(ks);

        Dictionary<string, List<int>> hy = new Dictionary<string, List<int>>();
        foreach (Raw w in raws) { if (w.c.helmY < 0) continue; if (!hy.ContainsKey(w.c.group)) hy[w.c.group] = new List<int>(); hy[w.c.group].Add(w.c.helmY); }
        Dictionary<string, List<int>> fy = new Dictionary<string, List<int>>();
        foreach (Raw w in raws) { if (!fy.ContainsKey(w.c.group)) fy[w.c.group] = new List<int>(); fy[w.c.group].Add(w.c.feet); }

        List<Cell> cells = new List<Cell>();
        foreach (Raw w in raws)
        {
            Cell c = w.c; string g = c.group;
            if (g == "jump" || g == "dead") { }
            else if (g == "tornado" || g == "whirl" || g == "dash" || g == "thrust" || g == "slash" || g == "guard" || g == "heavy" || g == "atk1" || g == "atk2")
                c.feet = hy.ContainsKey(g) ? Median(hy[g]) + idleK : Median(fy[g]);
            else c.feet = Median(fy[g]);

            bool[] keep = Own(src, W, H, w.cx, w.left, w.right, w.y0, w.y1); int ww = w.right - w.left;
            for (int sy = w.y0; sy < w.y1; sy++)
                for (int sx = w.left; sx < w.right; sx++)
                {
                    if (!keep[(sy - w.y0) * ww + (sx - w.left)]) continue;
                    int dx = AnchorX + (sx - w.cx), dy = FeetY + (c.feet - sy);
                    if (dx < 0 || dx >= CellW || dy < 0 || dy >= CellH) continue;
                    c.px[dy * CellW + dx] = src[(H - 1 - sy) * W + sx];
                }
            cells.Add(c);
        }
        return cells;
    }

    static float Height(Cell c)
    {
        int lo = 9999, hi = -1;
        for (int y = 0; y < CellH; y++) for (int x = 0; x < CellW; x++) if (c.px[y * CellW + x].a > 80) { if (y < lo) lo = y; if (y > hi) hi = y; }
        return hi - lo + 1;
    }

    static float MedianHeight(List<Cell> cells)
    {
        List<int> l = new List<int>(); foreach (Cell c in cells) if (c.group == "idle") l.Add((int)Height(c)); return Median(l);
    }

    static void WriteSheet(string path, Color32[] sheet, int SW, int SH, float ppu, List<SpriteRect> rects)
    {
        Texture2D t = new Texture2D(SW, SH, TextureFormat.RGBA32, false); t.SetPixels32(sheet);
        System.IO.File.WriteAllBytes(System.IO.Path.GetFullPath(path), t.EncodeToPNG());
        Object.DestroyImmediate(t);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        TextureImporter ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.textureType = TextureImporterType.Sprite; ti.spriteImportMode = SpriteImportMode.Multiple;
        ti.spritePixelsPerUnit = ppu; ti.filterMode = FilterMode.Point; ti.mipmapEnabled = false;
        ti.textureCompression = TextureImporterCompression.Uncompressed; ti.alphaIsTransparency = true; ti.maxTextureSize = 4096;
        ti.SaveAndReimport();
        SpriteDataProviderFactories f = new SpriteDataProviderFactories(); f.Init();
        ISpriteEditorDataProvider dp = f.GetSpriteEditorDataProviderFromObject(ti); dp.InitSpriteEditorDataProvider();
        dp.SetSpriteRects(rects.ToArray()); dp.Apply();
        ti.SaveAndReimport();
    }

    // one animation per row, one sprite per cell
    static void Slice(string path, List<Cell> cells, float ppu, string prefix)
    {
        List<string> groups = new List<string>();
        foreach (Cell c in cells) if (!groups.Contains(c.group)) groups.Add(c.group);
        int cols = 0; foreach (Cell c in cells) cols = Mathf.Max(cols, c.index + 1);
        int rows = groups.Count; int SW = cols * CellW, SH = rows * CellH;
        Color32[] sheet = new Color32[SW * SH];
        List<SpriteRect> rects = new List<SpriteRect>();
        foreach (Cell c in cells)
        {
            int rr = groups.IndexOf(c.group), cc = c.index; int oy = (rows - 1 - rr) * CellH, ox = cc * CellW;
            for (int y = 0; y < CellH; y++) for (int x = 0; x < CellW; x++) sheet[(oy + y) * SW + ox + x] = c.px[y * CellW + x];
            SpriteRect sr = new SpriteRect();
            sr.name = prefix + c.name; sr.rect = new Rect(ox, oy, CellW, CellH);
            sr.alignment = SpriteAlignment.Custom;
            sr.pivot = new Vector2(AnchorX / (float)CellW, (FeetY + FeetBelowPivot * ppu) / CellH);
            sr.spriteID = GUID.Generate();
            rects.Add(sr);
        }
        WriteSheet(path, sheet, SW, SH, ppu, rects);
    }

    // the flying wind crescents (slash effect, normal) -> their own sheet, centred pivots
    static List<Sprite> BuildFx(Color32[] src, int W, int H, out float ppu, System.Text.StringBuilder log)
    {
        int y0 = 852, y1 = 914, xa = 10, xb = 330;
        List<int[]> seg = new List<int[]>(); int st = -1, last = -1;
        for (int x = xa; x <= xb; x++)
        {
            int cnt = 0; for (int y = y0; y < y1; y++) if (FxPx(src[(H - 1 - y) * W + x])) cnt++;
            if (cnt > 0) { if (st < 0) st = x; last = x; }
            else if (st >= 0 && x - last > 1) { if (last - st > 6) seg.Add(new int[] { st, last }); st = -1; }
        }
        if (st >= 0 && last - st > 6) seg.Add(new int[] { st, last });
        log.AppendLine("fx segments " + seg.Count);
        int maxH = 0, maxW = 0; List<int[]> bb = new List<int[]>();
        foreach (int[] s in seg)
        {
            int lo = 9999, hi = -1; for (int y = y0; y < y1; y++) for (int x = s[0]; x <= s[1]; x++) if (FxPx(src[(H - 1 - y) * W + x])) { if (y < lo) lo = y; if (y > hi) hi = y; }
            bb.Add(new int[] { s[0], lo, s[1], hi }); maxH = Mathf.Max(maxH, hi - lo + 1); maxW = Mathf.Max(maxW, s[1] - s[0] + 1);
            log.AppendLine(" fx " + s[0] + "-" + s[1] + " y " + lo + "-" + hi);
        }
        int cw = maxW + 24, ch = maxH + 24; int n = bb.Count; int cols = Mathf.Min(8, n);
        Color32[] sheet = new Color32[cols * cw * ch]; List<SpriteRect> rects = new List<SpriteRect>();
        for (int i = 0; i < n && i < cols; i++)
        {
            int ox = i * cw, oy = 0; int[] b = bb[i]; int w = b[2] - b[0] + 1, h = b[3] - b[1] + 1;
            int px0 = (cw - w) / 2, py0 = (ch - h) / 2;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) sheet[(oy + py0 + (h - 1 - y)) * (cols * cw) + ox + px0 + x] = src[(H - 1 - (b[1] + y)) * W + b[0] + x];
            SpriteRect sr = new SpriteRect(); sr.name = "kfx_wind_" + i; sr.rect = new Rect(ox, oy, cw, ch); sr.alignment = SpriteAlignment.Center; sr.pivot = new Vector2(.5f, .5f); sr.spriteID = GUID.Generate(); rects.Add(sr);
        }
        ppu = Mathf.Max(1f, maxH / 3.4f);
        WriteSheet(FxSheet, sheet, cols * cw, ch, ppu, rects);
        List<Sprite> res = new List<Sprite>(); Dictionary<string, Sprite> all = new Dictionary<string, Sprite>();
        foreach (Object o in AssetDatabase.LoadAllAssetRepresentationsAtPath(FxSheet)) { Sprite s = o as Sprite; if (s != null) all[s.name] = s; }
        for (int i = 0; i < cols; i++) res.Add(all["kfx_wind_" + i]);
        return res;
    }

    static Sprite[] Pick(string path, string pre, string anim, int[] idx)
    {
        Dictionary<string, Sprite> all = new Dictionary<string, Sprite>();
        foreach (Object o in AssetDatabase.LoadAllAssetRepresentationsAtPath(path)) { Sprite s = o as Sprite; if (s != null) all[s.name] = s; }
        List<Sprite> l = new List<Sprite>();
        foreach (int i in idx) l.Add(all[pre + anim + "_" + i]);
        return l.ToArray();
    }

    static int[] Seq(int n) { int[] a = new int[n]; for (int i = 0; i < n; i++) a[i] = i; return a; }

    static void SetCurve(AnimationClip clip, Sprite[] frames, float length, bool loop)
    {
        EditorCurveBinding b = new EditorCurveBinding(); b.type = typeof(SpriteRenderer); b.path = ""; b.propertyName = "m_Sprite";
        foreach (EditorCurveBinding eb in AnimationUtility.GetObjectReferenceCurveBindings(clip)) if (eb.propertyName == "m_Sprite") { b = eb; }
        float step = length / frames.Length;
        ObjectReferenceKeyframe[] k = new ObjectReferenceKeyframe[frames.Length + 1];
        for (int i = 0; i < frames.Length; i++) { k[i] = new ObjectReferenceKeyframe(); k[i].time = i * step; k[i].value = frames[i]; }
        k[frames.Length] = new ObjectReferenceKeyframe(); k[frames.Length].time = length; k[frames.Length].value = loop ? frames[0] : frames[frames.Length - 1];
        AnimationUtility.SetObjectReferenceCurve(clip, b, k);
        AnimationClipSettings st = AnimationUtility.GetAnimationClipSettings(clip); st.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, st);
        EditorUtility.SetDirty(clip);
    }

    [MenuItem("Tools/Knight/Rebuild From Atlas")]
    public static string Build()
    {
        System.IO.Directory.CreateDirectory(System.IO.Path.GetFullPath(Dir));
        System.IO.Directory.CreateDirectory(System.IO.Path.GetFullPath(ClipDir));
        System.IO.Directory.CreateDirectory(System.IO.Path.GetFullPath("Assets/Resources"));
        System.Text.StringBuilder log = new System.Text.StringBuilder();

        Texture2D at = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        at.LoadImage(System.IO.File.ReadAllBytes(System.IO.Path.GetFullPath(Atlas)));
        int W = at.width, H = at.height; Color32[] src = at.GetPixels32(); Object.DestroyImmediate(at);

        int k1, k2;
        List<Cell> n = Cut(src, W, H, false, out k1), b = Cut(src, W, H, true, out k2);
        float h = Height(n.Find(c => c.name == "idle_0"));
        float ppu = MedianHeight(n) / TargetIdleHeight; float ppuB = MedianHeight(b) / TargetIdleHeight;
        log.AppendLine("idle px height " + h + " ppu " + ppu + "/" + ppuB + " berserk idle h " + Height(b.Find(c => c.name == "idle_0")) + " K " + k1 + "/" + k2);

        Slice(NormalSheet, n, ppu, "kn_"); Slice(BerserkSheet, b, ppuB, "bz_");
        float fxPpu; List<Sprite> fx = BuildFx(src, W, H, out fxPpu, log);

        RuntimeAnimatorController baseCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(BaseCtrl);
        string bk = Dir + "/OriginalClips"; System.IO.Directory.CreateDirectory(System.IO.Path.GetFullPath(bk));

        Dictionary<string, Sprite[]> nm = new Dictionary<string, Sprite[]>();
        nm["IDLE"] = Pick(NormalSheet, "kn_", "idle", Seq(7)); nm["RUN"] = Pick(NormalSheet, "kn_", "run", Seq(8));
        nm["Jump"] = Pick(NormalSheet, "kn_", "jump", Seq(4)); nm["Die"] = Pick(NormalSheet, "kn_", "dead", Seq(6));
        nm["DASH"] = Pick(NormalSheet, "kn_", "dash", Seq(4)); nm["attack1"] = Pick(NormalSheet, "kn_", "atk1", Seq(3));
        nm["attack2"] = Pick(NormalSheet, "kn_", "atk2", Seq(3)); nm["attack3"] = Pick(NormalSheet, "kn_", "heavy", Seq(5));
        nm["hurt"] = Pick(NormalSheet, "kn_", "hurt", Seq(2));

        Dictionary<string, Sprite[]> bm = new Dictionary<string, Sprite[]>();
        bm["IDLE"] = Pick(BerserkSheet, "bz_", "idle", Seq(8)); bm["RUN"] = Pick(BerserkSheet, "bz_", "run", Seq(8));
        bm["Jump"] = Pick(BerserkSheet, "bz_", "jump", Seq(4)); bm["Die"] = Pick(BerserkSheet, "bz_", "dead", Seq(5));
        bm["DASH"] = Pick(BerserkSheet, "bz_", "dash", Seq(6)); bm["attack1"] = Pick(BerserkSheet, "bz_", "slash", Seq(8));
        bm["attack2"] = Pick(BerserkSheet, "bz_", "thrust", Seq(6)); bm["attack3"] = Pick(BerserkSheet, "bz_", "whirl", Seq(7));
        bm["hurt"] = Pick(BerserkSheet, "bz_", "hurt", new int[] { 0, 2 });

        AnimatorOverrideController ov = new AnimatorOverrideController(baseCtrl);
        List<KeyValuePair<AnimationClip, AnimationClip>> pairs = new List<KeyValuePair<AnimationClip, AnimationClip>>();
        foreach (AnimationClip orig in baseCtrl.animationClips)
        {
            if (!nm.ContainsKey(orig.name)) { log.AppendLine("no mapping for " + orig.name); continue; }
            string bp = bk + "/" + orig.name + ".anim";
            if (AssetDatabase.LoadAssetAtPath<AnimationClip>(bp) == null) AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(orig), bp);
            AnimationClip srcClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(bp); float len = srcClip.length; bool loop = srcClip.isLooping;
            SetCurve(orig, nm[orig.name], len, loop);

            AnimationClip bc = new AnimationClip(); bc.name = "Berserker_" + orig.name; bc.frameRate = 60f;
            SetCurve(bc, bm[orig.name], len, loop);
            string path = ClipDir + "/Berserker_" + orig.name + ".anim";
            AssetDatabase.DeleteAsset(path); AssetDatabase.CreateAsset(bc, path);
            pairs.Add(new KeyValuePair<AnimationClip, AnimationClip>(orig, AssetDatabase.LoadAssetAtPath<AnimationClip>(path)));
            log.AppendLine(orig.name + " len " + len + " loop " + loop);
        }
        ov.ApplyOverrides(pairs);
        AssetDatabase.DeleteAsset(OverridePath); AssetDatabase.CreateAsset(ov, OverridePath);

        // ---- GUARD skill ----
        Sprite[] gd = Pick(NormalSheet, "kn_", "guard", Seq(7));
        GuardFrames gf = Resources.Load<GuardFrames>("GuardFrames");
        string gp = AssetDatabase.GetAssetPath(gf);
        if (AssetDatabase.LoadAssetAtPath<Object>(bk + "/GuardFrames.asset") == null) AssetDatabase.CopyAsset(gp, bk + "/GuardFrames.asset");
        gf.idle = nm["IDLE"]; gf.raise = new Sprite[] { gd[0], gd[1], gd[2] }; gf.hold = new Sprite[] { gd[3], gd[4], gd[5], gd[6] };
        gf.block = new Sprite[] { gd[2], gd[1], gd[2] }; gf.recover = new Sprite[] { gd[2], gd[1], gd[0] };
        EditorUtility.SetDirty(gf);

        // ---- TORNADO STRIKE skill ----
        Sprite[] tn = Pick(NormalSheet, "kn_", "tornado", Seq(5));
        string[] ids = AssetDatabase.FindAssets("t:TornadoStrikeData");
        foreach (string id in ids)
        {
            string tp = AssetDatabase.GUIDToAssetPath(id); TornadoStrikeData t = AssetDatabase.LoadAssetAtPath<TornadoStrikeData>(tp);
            if (AssetDatabase.LoadAssetAtPath<Object>(bk + "/TornadoStrike.asset") == null) AssetDatabase.CopyAsset(tp, bk + "/TornadoStrike.asset");
            t.windUp = new Sprite[] { nm["IDLE"][0], tn[0], tn[1] };
            t.slashBody = new Sprite[] { tn[2], tn[3], tn[4] };
            Sprite[] fl = new Sprite[Mathf.Min(4, fx.Count)]; for (int i = 0; i < fl.Length; i++) fl[i] = fx[i];
            t.windFlight = fl;
            List<Sprite> dis = new List<Sprite>(); for (int i = fl.Length; i < fx.Count; i++) dis.Add(fx[i]); if (dis.Count == 0) dis.Add(fx[fx.Count - 1]);
            t.dissipate = dis.ToArray();
            t.recovery = new Sprite[] { nm["IDLE"][0], nm["IDLE"][1], nm["IDLE"][2] };
            EditorUtility.SetDirty(t);
        }
        AssetDatabase.SaveAssets();
        return log.ToString();
    }
}
