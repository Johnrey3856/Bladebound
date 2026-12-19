using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;

// Rebuilds the BERSERKER animations from "Phase 2 Knight Sprite Sheet (1).png".
// Same moves as the normal warrior (same clip lengths / timings), one animation per row,
// one sprite per roomy cell so every sprite can be edited on its own.
public static class PhaseTwoTools
{
    const string Src = "Assets/Bladebound/Player/Phase 2 Knight Sprite Sheet (1).png";
    const string Sheet = "Assets/Bladebound/Player/Knight/Knight_Berserker.png";
    const string ClipDir = "Assets/Bladebound/Player/Berserker/Clips";
    const string OverridePath = "Assets/Resources/BerserkerOverride.overrideController";
    const string BaseCtrl = "Assets/animation/Warrior Animation/Player.controller";
    const int CellW = 260, CellH = 160, AnchorX = 90, FeetY = 14, XMin = 190;
    const float TargetHeight = 3.53f, FeetBelowPivot = 2.1f;

    class Row { public string name; public int y0, y1; public int[] cx; }

    static readonly Row[] Rows = {
        new Row { name = "idle",   y0 = 120, y1 = 231, cx = new int[] { 277, 410, 539, 682, 824, 961, 1098, 1237 } },
        new Row { name = "run",    y0 = 231, y1 = 341, cx = new int[] { 284, 420, 554, 693, 832, 971, 1110, 1253 } },
        new Row { name = "slash",  y0 = 341, y1 = 457, cx = new int[] { 274, 418, 552, 692, 837, 1003, 1193, 1346 } },
        new Row { name = "thrust", y0 = 455, y1 = 556, cx = new int[] { 279, 416, 553, 701, 850, 1022, 1251 } },
        new Row { name = "whirl",  y0 = 557, y1 = 674, cx = new int[] { 282, 414, 555, 699, 862, 1043, 1250 } },
        new Row { name = "dash",   y0 = 675, y1 = 766, cx = new int[] { 282, 421, 587, 775, 937, 1127 } },
        new Row { name = "hurt",   y0 = 768, y1 = 869, cx = new int[] { 277, 436, 590, 753, 929 } },
        new Row { name = "dead",   y0 = 872, y1 = 946, cx = new int[] { 275, 564, 797, 1047, 1296 } },
    };

    static bool IsHelm(Color32 q)
    {
        if (q.a < 200) return false;
        int mx = Mathf.Max(q.r, Mathf.Max(q.g, q.b)), mn = Mathf.Min(q.r, Mathf.Min(q.g, q.b));
        return mx < 120 && mn > 22 && mx - mn < 50;
    }

    static int Median(List<int> l) { List<int> c = new List<int>(l); c.Sort(); return c[c.Count / 2]; }

    [MenuItem("Tools/Knight/Build Phase 2 Berserker")]
    public static string Build()
    {
        System.Text.StringBuilder log = new System.Text.StringBuilder();
        Texture2D at = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        at.LoadImage(System.IO.File.ReadAllBytes(System.IO.Path.GetFullPath(Src)));
        int W = at.width, H = at.height; Color32[] src = at.GetPixels32(); Object.DestroyImmediate(at);

        int nRows = Rows.Length, cols = 8;
        List<int>[][] owned = new List<int>[nRows][]; int[][] helmY = new int[nRows][]; int[][] lowY = new int[nRows][];
        for (int r = 0; r < nRows; r++)
        {
            Row row = Rows[r]; int n = row.cx.Length; int h = row.y1 - row.y0, w = W;
            bool[] op = new bool[w * h]; int[] lab = new int[w * h];
            for (int y = 0; y < h; y++) for (int x = XMin; x < w; x++)
            { Color32 q = src[(H - 1 - (row.y0 + y)) * W + x]; op[y * w + x] = q.a > 25 && !(q.b > q.r + 10); }
            int[] bound = new int[n + 1]; bound[0] = XMin; bound[n] = W;
            for (int i = 1; i < n; i++)
            {
                int mid = (row.cx[i - 1] + row.cx[i]) / 2, lo = row.cx[i - 1] + 25, hi = row.cx[i] - 25, best = mid, bc = int.MaxValue;
                for (int x = lo; x <= hi; x++) { int c = 0; for (int y = 0; y < h; y++) if (op[y * w + x]) c++; if (c < bc || (c == bc && Mathf.Abs(x - mid) < Mathf.Abs(best - mid))) { bc = c; best = x; } }
                bound[i] = best;
            }
            owned[r] = new List<int>[n]; for (int i = 0; i < n; i++) owned[r][i] = new List<int>();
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
                if (px.Count < 30) continue;
                HashSet<int> seeds = new HashSet<int>(); long sumx = 0;
                foreach (int p in px)
                {
                    int x = p % w, y = p / w; sumx += x;
                    if (!IsHelm(src[(H - 1 - (row.y0 + y)) * W + x])) continue;
                    for (int i = 0; i < n; i++) if (Mathf.Abs(x - row.cx[i]) <= 18) { seeds.Add(i); break; }
                }
                int owner = 0;
                if (seeds.Count == 1) { foreach (int s in seeds) owner = s; }
                else if (seeds.Count == 0) { int cxm = (int)(sumx / px.Count); for (int i = 0; i < n; i++) if (row.cx[i] <= cxm + 40) owner = i; }
                foreach (int p in px)
                {
                    int x = p % w, y = p / w; int o = owner;
                    if (seeds.Count > 1) { o = 0; for (int i = 0; i < n; i++) if (x >= bound[i]) o = i; }
                    owned[r][o].Add((row.y0 + y) * 4096 + x);
                }
            }
            helmY[r] = new int[n]; lowY[r] = new int[n];
            for (int i = 0; i < n; i++)
            {
                int sum = 0, cnt = 0, low = row.y0;
                foreach (int pk in owned[r][i])
                {
                    int x = pk % 4096, y = pk / 4096;
                    if (Mathf.Abs(x - row.cx[i]) <= 30) { if (y > low) low = y; if (IsHelm(src[(H - 1 - y) * W + x])) { sum += y; cnt++; } }
                }
                helmY[r][i] = cnt > 20 ? sum / cnt : -1; lowY[r][i] = low;
            }
        }

        // feet: lowest pixel of the idle row; other rows use the helmet height + the same helmet->feet distance
        List<int> ks = new List<int>(), idleHeights = new List<int>();
        for (int i = 0; i < Rows[0].cx.Length; i++)
        {
            if (helmY[0][i] > 0) ks.Add(lowY[0][i] - helmY[0][i]);
            int top = int.MaxValue; foreach (int pk in owned[0][i]) { int x = pk % 4096, y = pk / 4096; if (Mathf.Abs(x - Rows[0].cx[i]) <= 45 && y < top) top = y; }
            idleHeights.Add(lowY[0][i] - top + 1);
        }
        int K = Median(ks); float bodyH = Median(idleHeights); float ppu = bodyH / TargetHeight;
        log.AppendLine("body height " + bodyH + " ppu " + ppu + " K " + K);

        int SW = cols * CellW, SH = nRows * CellH; Color32[] sheet = new Color32[SW * SH]; List<SpriteRect> rects = new List<SpriteRect>();
        for (int r = 0; r < nRows; r++)
        {
            Row row = Rows[r]; int n = row.cx.Length;
            List<int> hs = new List<int>(), lows = new List<int>(); for (int i = 0; i < n; i++) { if (helmY[r][i] > 0) hs.Add(helmY[r][i]); lows.Add(lowY[r][i]); }
            int rowFeet = (row.name == "dead" || row.name == "idle" || row.name == "run" || hs.Count == 0) ? Median(lows) : Median(hs) + K;
            for (int i = 0; i < n; i++)
            {
                int feet = row.name == "dead" ? lowY[r][i] : rowFeet;
                int oy = (nRows - 1 - r) * CellH, ox = i * CellW;
                foreach (int pk in owned[r][i])
                {
                    int sx = pk % 4096, sy = pk / 4096; int dx = AnchorX + (sx - row.cx[i]), dy = FeetY + (feet - sy);
                    if (dx < 0 || dx >= CellW || dy < 0 || dy >= CellH) continue;
                    sheet[(oy + dy) * SW + ox + dx] = src[(H - 1 - sy) * W + sx];
                }
                SpriteRect sr = new SpriteRect(); sr.name = "bz_" + row.name + "_" + i; sr.rect = new Rect(ox, oy, CellW, CellH);
                sr.alignment = SpriteAlignment.Custom; sr.pivot = new Vector2(AnchorX / (float)CellW, (FeetY + FeetBelowPivot * ppu) / CellH); sr.spriteID = GUID.Generate(); rects.Add(sr);
            }
        }
        Texture2D t = new Texture2D(SW, SH, TextureFormat.RGBA32, false); t.SetPixels32(sheet);
        System.IO.File.WriteAllBytes(System.IO.Path.GetFullPath(Sheet), t.EncodeToPNG()); Object.DestroyImmediate(t);
        AssetDatabase.ImportAsset(Sheet, ImportAssetOptions.ForceUpdate);
        TextureImporter ti = (TextureImporter)AssetImporter.GetAtPath(Sheet);
        ti.textureType = TextureImporterType.Sprite; ti.spriteImportMode = SpriteImportMode.Multiple; ti.spritePixelsPerUnit = ppu; ti.filterMode = FilterMode.Point;
        ti.mipmapEnabled = false; ti.textureCompression = TextureImporterCompression.Uncompressed; ti.alphaIsTransparency = true; ti.maxTextureSize = 4096;
        ti.SaveAndReimport();
        SpriteDataProviderFactories fac = new SpriteDataProviderFactories(); fac.Init();
        ISpriteEditorDataProvider dp = fac.GetSpriteEditorDataProviderFromObject(ti); dp.InitSpriteEditorDataProvider(); dp.SetSpriteRects(rects.ToArray()); dp.Apply(); ti.SaveAndReimport();

        // ---- clips: the normal warrior's clips (same lengths) with the Phase 2 frames ----
        Dictionary<string, Sprite> all = new Dictionary<string, Sprite>();
        foreach (Object o in AssetDatabase.LoadAllAssetRepresentationsAtPath(Sheet)) { Sprite s = o as Sprite; if (s != null) all[s.name] = s; }
        System.Func<string, int[], Sprite[]> Get = (a, idx) => { List<Sprite> l = new List<Sprite>(); foreach (int i in idx) l.Add(all["bz_" + a + "_" + i]); return l.ToArray(); };
        System.Func<int, int[]> Seq = k => { int[] a = new int[k]; for (int i = 0; i < k; i++) a[i] = i; return a; };
        Dictionary<string, Sprite[]> map = new Dictionary<string, Sprite[]>();
        map["IDLE"] = Get("idle", Seq(8)); map["RUN"] = Get("run", Seq(8)); map["Jump"] = Get("run", new int[] { 0, 2, 4, 6 });
        map["Die"] = Get("dead", Seq(5)); map["DASH"] = Get("dash", Seq(6)); map["attack1"] = Get("slash", Seq(8));
        map["attack2"] = Get("thrust", Seq(7)); map["attack3"] = Get("whirl", Seq(7)); map["hurt"] = Get("hurt", new int[] { 1, 2 });

        System.IO.Directory.CreateDirectory(System.IO.Path.GetFullPath(ClipDir));
        RuntimeAnimatorController baseCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(BaseCtrl);
        AnimatorOverrideController ov = new AnimatorOverrideController(baseCtrl);
        List<KeyValuePair<AnimationClip, AnimationClip>> pairs = new List<KeyValuePair<AnimationClip, AnimationClip>>();
        foreach (AnimationClip orig in baseCtrl.animationClips)
        {
            Sprite[] frames = map[orig.name]; float len = orig.length; bool loop = orig.isLooping;
            AnimationClip clip = new AnimationClip(); clip.name = "Berserker_" + orig.name; clip.frameRate = 60f;
            EditorCurveBinding b = new EditorCurveBinding(); b.type = typeof(SpriteRenderer); b.path = ""; b.propertyName = "m_Sprite";
            float step = len / frames.Length; ObjectReferenceKeyframe[] k = new ObjectReferenceKeyframe[frames.Length + 1];
            for (int i = 0; i < frames.Length; i++) { k[i] = new ObjectReferenceKeyframe(); k[i].time = i * step; k[i].value = frames[i]; }
            k[frames.Length] = new ObjectReferenceKeyframe(); k[frames.Length].time = len; k[frames.Length].value = loop ? frames[0] : frames[frames.Length - 1];
            AnimationUtility.SetObjectReferenceCurve(clip, b, k);
            AnimationClipSettings cs = AnimationUtility.GetAnimationClipSettings(clip); cs.loopTime = loop; AnimationUtility.SetAnimationClipSettings(clip, cs);
            string path = ClipDir + "/Berserker_" + orig.name + ".anim"; AssetDatabase.DeleteAsset(path); AssetDatabase.CreateAsset(clip, path);
            pairs.Add(new KeyValuePair<AnimationClip, AnimationClip>(orig, AssetDatabase.LoadAssetAtPath<AnimationClip>(path)));
            log.AppendLine(orig.name + " " + frames.Length + " frames, " + len + "s");
        }
        ov.ApplyOverrides(pairs); AssetDatabase.DeleteAsset(OverridePath); AssetDatabase.CreateAsset(ov, OverridePath); AssetDatabase.SaveAssets();
        return log.ToString();
    }
}
