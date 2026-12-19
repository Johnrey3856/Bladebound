using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

// Cuts the cleaned Sky Sentinel / Storm Harpy sheets into frames.
public static class SkyEnemySlicer
{
    // pivot modes: c = weight centre of the picture, m = middle of the box, b = bottom centre
    private class F
    {
        public string name; public int id; public int[] rect; public char piv;
        public F(string n, int i, char p) { name = n; id = i; piv = p; }
        public F(string n, int[] r, char p) { name = n; id = -1; rect = r; piv = p; }
    }

    private static List<F> Sentinel()
    {
        List<F> l = new List<F>();
        int[] idle = { 3, 4, 5, 6, 7, 8 };
        for (int i = 0; i < idle.Length; i++) l.Add(new F("sk_idle_" + i, idle[i], 'c'));

        l.Add(new F("sk_float_0", 9, 'c'));
        l.Add(new F("sk_float_1", 10, 'c'));
        l.Add(new F("sk_float_2", new int[] { 848, 40, 958, 196 }, 'c'));
        l.Add(new F("sk_float_3", new int[] { 958, 40, 1056, 196 }, 'c'));
        l.Add(new F("sk_float_4", 12, 'c'));
        l.Add(new F("sk_float_5", 13, 'c'));

        int[] bolt = { 21, 22, 23, 24, 25 };
        for (int i = 0; i < bolt.Length; i++) l.Add(new F("sk_bolt_" + i, bolt[i], 'c'));

        int[] beam = { 30, 31, 32, 33, 34, 35 };
        for (int i = 0; i < beam.Length; i++) l.Add(new F("sk_beam_" + i, beam[i], 'c'));

        int[] barrage = { 48, 49, 50, 51, 52, 53 };
        for (int i = 0; i < barrage.Length; i++) l.Add(new F("sk_barrage_" + i, barrage[i], 'c'));
        l.Add(new F("sk_barrage_6", new int[] { 680, 470, 762, 590 }, 'c'));

        l.Add(new F("sk_barrier_0", 91, 'c'));
        l.Add(new F("sk_barrier_1", 92, 'c'));
        l.Add(new F("sk_barrier_2", new int[] { 255, 676, 352, 782 }, 'c'));
        l.Add(new F("sk_barrier_3", 86, 'c'));
        l.Add(new F("sk_barrier_4", 97, 'c'));
        l.Add(new F("sk_barrier_5", 87, 'c'));

        int[] hurt = { 121, 112, 113, 114, 115 };
        for (int i = 0; i < hurt.Length; i++) l.Add(new F("sk_hurt_" + i, hurt[i], 'c'));

        l.Add(new F("sk_death_0", 117, 'c'));
        l.Add(new F("sk_death_1", 118, 'c'));
        l.Add(new F("sk_death_2", 119, 'c'));
        l.Add(new F("sk_death_3", new int[] { 712, 892, 830, 992 }, 'c'));
        l.Add(new F("sk_death_4", new int[] { 832, 900, 925, 1000 }, 'c'));

        // effects
        l.Add(new F("sk_fx_bolt", 26, 'm'));
        l.Add(new F("sk_fx_impact", 29, 'm'));
        l.Add(new F("sk_fx_orb_0", 62, 'm'));
        l.Add(new F("sk_fx_orb_1", 63, 'm'));
        l.Add(new F("sk_fx_orb_2", 64, 'm'));
        l.Add(new F("sk_fx_orb_3", 65, 'm'));
        l.Add(new F("sk_fx_beam", 36, 'b'));
        l.Add(new F("sk_fx_beamring", 39, 'm'));
        int[] pulse = { 104, 105, 98, 99, 101 };
        for (int i = 0; i < pulse.Length; i++) l.Add(new F("sk_fx_pulse_" + i, pulse[i], 'm'));
        return l;
    }

    private static List<F> Harpy()
    {
        List<F> l = new List<F>();
        for (int i = 0; i < 7; i++) l.Add(new F("hp_idle_" + i, 3 + i, 'c'));
        for (int i = 0; i < 7; i++) l.Add(new F("hp_fly_" + i, 10 + i, 'c'));

        l.Add(new F("hp_slash_0", 17, 'c'));
        l.Add(new F("hp_slash_1", 19, 'c'));
        l.Add(new F("hp_slash_2", 26, 'c'));
        l.Add(new F("hp_slash_3", new int[] { 446, 272, 520, 396 }, 'c'));
        l.Add(new F("hp_slash_4", 27, 'c'));
        l.Add(new F("hp_slash_5", 28, 'c'));

        int[] dive = { 36, 37, 38, 39, 40, 33, 34, 41 };
        for (int i = 0; i < dive.Length; i++) l.Add(new F("hp_dive_" + i, dive[i], 'c'));

        l.Add(new F("hp_thunder_0", 46, 'c'));
        l.Add(new F("hp_thunder_1", new int[] { 122, 621, 236, 738 }, 'c'));
        l.Add(new F("hp_thunder_2", 48, 'c'));
        l.Add(new F("hp_thunder_3", 49, 'c'));
        l.Add(new F("hp_thunder_4", 50, 'c'));

        l.Add(new F("hp_retreat_0", 88, 'c'));
        l.Add(new F("hp_retreat_1", new int[] { 196, 778, 268, 862 }, 'c'));
        l.Add(new F("hp_retreat_2", new int[] { 367, 774, 416, 862 }, 'c'));
        l.Add(new F("hp_retreat_3", new int[] { 477, 776, 548, 860 }, 'c'));
        l.Add(new F("hp_retreat_4", new int[] { 668, 770, 746, 864 }, 'c'));

        l.Add(new F("hp_hurt_0", new int[] { 10, 901, 106, 1004 }, 'c'));
        l.Add(new F("hp_hurt_1", 105, 'c'));
        l.Add(new F("hp_hurt_2", 106, 'c'));
        l.Add(new F("hp_hurt_3", 107, 'c'));

        l.Add(new F("hp_death_0", new int[] { 386, 904, 458, 1000 }, 'c'));
        l.Add(new F("hp_death_1", 115, 'c'));
        l.Add(new F("hp_death_2", 116, 'c'));
        l.Add(new F("hp_death_3", 117, 'c'));

        // effects
        int[] sl = { 29, 22, 23, 24, 25, 30 };
        for (int i = 0; i < sl.Length; i++) l.Add(new F("hp_fx_slash_" + i, sl[i], 'm'));
        l.Add(new F("hp_fx_dive_0", new int[] { 846, 438, 900, 594 }, 'b'));
        l.Add(new F("hp_fx_dive_1", new int[] { 960, 438, 1000, 594 }, 'b'));
        l.Add(new F("hp_fx_dive_2", 42, 'b'));
        l.Add(new F("hp_fx_dive_3", 43, 'b'));
        l.Add(new F("hp_fx_dive_4", 44, 'b'));
        l.Add(new F("hp_fx_dive_5", 45, 'b'));
        l.Add(new F("hp_fx_feather", 109, 'm'));
        l.Add(new F("hp_fx_spark", 110, 'm'));
        l.Add(new F("hp_fx_circle", 111, 'm'));
        l.Add(new F("hp_fx_puff", 112, 'm'));
        int[] gust = { 93, 94, 95, 96, 97, 98 };
        for (int i = 0; i < gust.Length; i++) l.Add(new F("hp_fx_gust_" + i, gust[i], 'm'));
        return l;
    }

    public static string SliceAll()
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine(Slice("SkySentinel", Sentinel()));
        sb.AppendLine(Slice("StormHarpy", Harpy()));
        return sb.ToString();
    }

    private static string Slice(string sheet, List<F> frames)
    {
        string path = SkyEnemyTools.Dir + sheet + "_clean.png";
        int W, H;
        Color32[] px = SkyEnemyTools.ReadPixels(path, out W, out H);
        List<int[]> comps = SkyEnemyTools.Components(sheet, 1, 40);

        TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Multiple;
        ti.spritePixelsPerUnit = 100f;
        ti.filterMode = FilterMode.Bilinear;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.maxTextureSize = 2048;
        ti.SaveAndReimport();

        SpriteDataProviderFactories fac = new SpriteDataProviderFactories();
        fac.Init();
        ISpriteEditorDataProvider dp = fac.GetSpriteEditorDataProviderFromObject(ti);
        dp.InitSpriteEditorDataProvider();

        List<SpriteRect> rects = new List<SpriteRect>();
        List<SpriteNameFileIdPair> pairs = new List<SpriteNameFileIdPair>();
        StringBuilder sb = new StringBuilder();
        sb.AppendLine("== " + sheet);

        foreach (F f in frames)
        {
            int x0, y0, x1, y1;   // top-down pixel box, x1/y1 exclusive
            if (f.id >= 0)
            {
                int[] c = comps[f.id];
                x0 = c[0]; y0 = c[1]; x1 = c[0] + c[2]; y1 = c[1] + c[3];
            }
            else
            {
                x0 = f.rect[0]; y0 = f.rect[1]; x1 = f.rect[2]; y1 = f.rect[3];
            }

            // tight box + weight centre of the pixels inside
            int bx0 = W, by0 = H, bx1 = 0, by1 = 0;
            double sx = 0, sy = 0, sw = 0;
            for (int y = y0; y < y1 && y < H; y++)
                for (int x = x0; x < x1 && x < W; x++)
                {
                    int a = px[(H - 1 - y) * W + x].a;
                    if (a == 0) continue;
                    if (x < bx0) bx0 = x; if (x > bx1) bx1 = x; if (y < by0) by0 = y; if (y > by1) by1 = y;
                    sx += x * (double)a; sy += y * (double)a; sw += a;
                }

            if (sw <= 0) { sb.AppendLine("EMPTY " + f.name); continue; }

            int w = bx1 - bx0 + 1, h = by1 - by0 + 1;
            float px0, py0;
            if (f.piv == 'c') { px0 = (float)((sx / sw - bx0 + 0.5) / w); py0 = (float)(1.0 - (sy / sw - by0 + 0.5) / h); }
            else if (f.piv == 'b') { px0 = 0.5f; py0 = 0f; }
            else { px0 = 0.5f; py0 = 0.5f; }

            SpriteRect r = new SpriteRect();
            r.name = f.name;
            r.spriteID = GUID.Generate();
            r.rect = new Rect(bx0, H - 1 - by1, w, h);
            r.alignment = SpriteAlignment.Custom;
            r.pivot = new Vector2(px0, py0);
            rects.Add(r);
            pairs.Add(new SpriteNameFileIdPair(r.name, r.spriteID));
            sb.AppendLine(f.name + " " + bx0 + "," + by0 + " " + w + "x" + h);
        }

        dp.SetSpriteRects(rects.ToArray());
        ISpriteNameFileIdDataProvider nf = dp.GetDataProvider<ISpriteNameFileIdDataProvider>();
        nf.SetNameFileIdPairs(pairs);
        dp.Apply();
        ti.SaveAndReimport();
        return sb.ToString();
    }
}
