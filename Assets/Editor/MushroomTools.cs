using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

// Cuts the Giant Mushroom Platforms sheet into pieces (Mush_0, Mush_1, ...) so Level 10 can use them.
public static class MushroomTools
{
    public const string Sheet = "Assets/Bladebound/Platform/Giant Mushroom Platforms.png";

    // x, yTop, w, h in sheet pixels (y counted from the top)
    public static List<int[]> Comps() { return Comps(Sheet); }

    public static List<int[]> Comps(string path)
    {
        Texture2D t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        ImageConversion.LoadImage(t, System.IO.File.ReadAllBytes(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", path))));
        int W = t.width, H = t.height;
        Color32[] px = t.GetPixels32();   // row 0 = bottom
        Object.DestroyImmediate(t);

        bool[] mask = new bool[W * H];
        for (int i = 0; i < mask.Length; i++) mask[i] = px[i].a >= 70;

        // dilate by 3 pixels (horizontal then vertical) so thin gaps do not split one object
        int R = 3;
        bool[] tmp = new bool[W * H];
        bool[] dil = new bool[W * H];
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                bool on = false;
                for (int k = -R; k <= R && !on; k++) { int xx = x + k; if (xx >= 0 && xx < W && mask[y * W + xx]) on = true; }
                tmp[y * W + x] = on;
            }
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                bool on = false;
                for (int k = -R; k <= R && !on; k++) { int yy = y + k; if (yy >= 0 && yy < H && tmp[yy * W + x]) on = true; }
                dil[y * W + x] = on;
            }

        int[] label = new int[W * H];
        List<int[]> boxes = new List<int[]>();   // minx, maxx, miny, maxy (row from bottom), count
        Stack<int> stack = new Stack<int>();
        int id = 0;

        for (int s = 0; s < W * H; s++)
        {
            if (!dil[s] || label[s] != 0) continue;
            id++;
            int[] b = { W, 0, H, 0, 0 };
            label[s] = id; stack.Push(s);
            while (stack.Count > 0)
            {
                int p = stack.Pop();
                int px0 = p % W, py0 = p / W;
                if (mask[p])
                {
                    if (px0 < b[0]) b[0] = px0; if (px0 > b[1]) b[1] = px0;
                    if (py0 < b[2]) b[2] = py0; if (py0 > b[3]) b[3] = py0;
                    b[4]++;
                }
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dy == 0) continue;
                        int nx = px0 + dx, ny = py0 + dy;
                        if (nx < 0 || ny < 0 || nx >= W || ny >= H) continue;
                        int q = ny * W + nx;
                        if (dil[q] && label[q] == 0) { label[q] = id; stack.Push(q); }
                    }
            }
            boxes.Add(b);
        }

        List<int[]> result = new List<int[]>();
        foreach (int[] b in boxes)
        {
            if (b[4] < 60) continue;                 // specks
            int w = b[1] - b[0] + 1, h = b[3] - b[2] + 1;
            int yTop = H - 1 - b[3];
            result.Add(new int[] { b[0], yTop, w, h });
        }

        result.Sort((a, c) =>
        {
            int ra = (a[1] + a[3] / 2) / 110, rc = (c[1] + c[3] / 2) / 110;
            if (ra != rc) return ra.CompareTo(rc);
            return a[0].CompareTo(c[0]);
        });

        return result;
    }

    public static string List()
    {
        StringBuilder sb = new StringBuilder();
        List<int[]> c = Comps();
        for (int i = 0; i < c.Count; i++) sb.AppendLine(i + ": " + c[i][0] + "," + c[i][1] + " " + c[i][2] + "x" + c[i][3]);
        return sb.ToString();
    }

    // draws numbers next to the sheet shown by the viewer (sheet centre at 0,-900)
    public static string Numbers() { return Numbers(Sheet); }

    public static string Numbers(string path)
    {
        GameObject old = GameObject.Find("MushNumbers");
        if (old != null) Object.DestroyImmediate(old);
        GameObject root = new GameObject("MushNumbers");
        List<int[]> c = Comps(path);
        for (int i = 0; i < c.Count; i++)
        {
            GameObject g = new GameObject("n" + i);
            g.transform.SetParent(root.transform, false);
            float x = (c[i][0] + c[i][2] * 0.5f) / 100f - 7.68f;
            float y = -900f + 5.12f - (c[i][1] + c[i][3] * 0.5f) / 100f;
            g.transform.position = new Vector3(x, y, -1f);
            TextMesh tm = g.AddComponent<TextMesh>();
            tm.text = i.ToString();
            tm.characterSize = 0.1f; tm.fontSize = 64;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.color = new Color(0f, 1f, 0.2f);
            g.GetComponent<MeshRenderer>().sortingOrder = 200;

            // outline box
            GameObject bx = new GameObject("b" + i);
            bx.transform.SetParent(root.transform, false);
            LineRenderer lr = bx.AddComponent<LineRenderer>();
            lr.useWorldSpace = true; lr.loop = true; lr.positionCount = 4; lr.widthMultiplier = 0.015f;
            lr.material = new Material(Shader.Find("Sprites/Default")); lr.startColor = lr.endColor = new Color(1f, 1f, 0f);
            lr.sortingOrder = 199;
            float x0 = c[i][0] / 100f - 7.68f, x1 = (c[i][0] + c[i][2]) / 100f - 7.68f;
            float y0 = -900f + 5.12f - c[i][1] / 100f, y1 = -900f + 5.12f - (c[i][1] + c[i][3]) / 100f;
            lr.SetPositions(new Vector3[] { new Vector3(x0, y0, -1f), new Vector3(x1, y0, -1f), new Vector3(x1, y1, -1f), new Vector3(x0, y1, -1f) });
        }
        return c.Count + " boxes";
    }

    // slices the sheet in place: Mush_0 ... Mush_n  (pivot in the middle)
    public static string Slice()
    {
        List<int[]> c = Comps();
        int H = 1024;

        TextureImporter ti = AssetImporter.GetAtPath(Sheet) as TextureImporter;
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

        // extra cut-outs: chain+ball of the mace, its bar, one saw, one boulder
        List<int[]> ex = new List<int[]>();
        List<string> exNames = new List<string>();
        int[] m = c[18]; ex.Add(new int[] { m[0], m[1] + 24, m[2], m[3] - 24 }); exNames.Add("Mush_mace");
        ex.Add(new int[] { m[0], m[1], m[2], 24 }); exNames.Add("Mush_bar");
        int[] sw = c[20]; ex.Add(new int[] { sw[0], sw[1] + 34, 88, sw[3] - 34 }); exNames.Add("Mush_saw");
        int[] bo = c[52]; int bx = bo[0] + (int)(bo[2] * 0.735f); ex.Add(new int[] { bx, bo[1], bo[0] + bo[2] - bx, bo[3] }); exNames.Add("Mush_boulder");

        for (int i = 0; i < c.Count; i++)
        {
            SpriteRect r = new SpriteRect();
            r.name = "Mush_" + i;
            r.spriteID = GUID.Generate();
            r.rect = new Rect(c[i][0], H - (c[i][1] + c[i][3]), c[i][2], c[i][3]);
            r.alignment = SpriteAlignment.Center;
            r.pivot = new Vector2(0.5f, 0.5f);
            rects.Add(r);
            pairs.Add(new SpriteNameFileIdPair(r.name, r.spriteID));
        }

        for (int i = 0; i < ex.Count; i++)
        {
            SpriteRect r = new SpriteRect();
            r.name = exNames[i];
            r.spriteID = GUID.Generate();
            r.rect = new Rect(ex[i][0], H - (ex[i][1] + ex[i][3]), ex[i][2], ex[i][3]);
            r.alignment = SpriteAlignment.Center;
            r.pivot = new Vector2(0.5f, 0.5f);
            rects.Add(r);
            pairs.Add(new SpriteNameFileIdPair(r.name, r.spriteID));
        }

        dp.SetSpriteRects(rects.ToArray());
        dp.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(pairs);
        dp.Apply();
        ti.SaveAndReimport();
        return "sliced " + c.Count;
    }
}
