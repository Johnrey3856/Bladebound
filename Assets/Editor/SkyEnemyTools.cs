using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

// Editor helpers used while slicing the Sky Sentinel / Storm Harpy sheets.
public static class SkyEnemyTools
{
    public const string Dir = "Assets/Assets2/SkyEnemies/Sprites/";

    // the Grave Knight and Coffin Mimic keep their own folders
    public static string SheetPath(string sheet)
    {
        if (sheet == "GraveKnight" || sheet == "CoffinMimic" || sheet == "JaguarWarrior" || sheet == "TempleGuardian" || sheet == "BogCrawler" || sheet == "LavaTurtle" || sheet == "LavaSerpent")
            return "Assets/Assets2/Enemies/" + sheet + "/Sprites/" + sheet + "_clean.png";

        return Dir + sheet + "_clean.png";
    }

    public static Color32[] ReadPixels(string assetPath, out int w, out int h)
    {
        Texture2D src = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        w = src.width; h = src.height;
        RenderTexture rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
        Graphics.Blit(src, rt);
        RenderTexture prev = RenderTexture.active;
        RenderTexture.active = rt;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        RenderTexture.active = prev;
        RenderTexture.ReleaseTemporary(rt);
        Color32[] px = tex.GetPixels32();
        Object.DestroyImmediate(tex);
        return px;
    }

    // connected pieces of the sheet: {x, yTop, w, h, count}, in reading order
    public static List<int[]> Components(string sheet, int dilate, int minCount)
    {
        int W, H;
        Color32[] px = ReadPixels(SheetPath(sheet), out W, out H);
        int B = 2, gw = W / B, gh = H / B;
        bool[] g = new bool[gw * gh];
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
                if (px[y * W + x].a > 0) g[(y / B) * gw + (x / B)] = true;

        bool[] d = new bool[gw * gh];
        for (int y = 0; y < gh; y++)
            for (int x = 0; x < gw; x++)
                if (g[y * gw + x])
                    for (int dy = -dilate; dy <= dilate; dy++)
                        for (int dx = -dilate; dx <= dilate; dx++)
                        {
                            int yy = y + dy, xx = x + dx;
                            if (yy >= 0 && yy < gh && xx >= 0 && xx < gw) d[yy * gw + xx] = true;
                        }

        int[] lab = new int[gw * gh];
        int nl = 0;
        Stack<int> st = new Stack<int>();
        List<int[]> boxes = new List<int[]>();

        for (int i = 0; i < gw * gh; i++)
        {
            if (!d[i] || lab[i] != 0) continue;
            nl++;
            int x0 = gw, y0 = gh, x1 = 0, y1 = 0, cnt = 0;
            st.Push(i); lab[i] = nl;
            while (st.Count > 0)
            {
                int c = st.Pop();
                int cx = c % gw, cy = c / gw;
                if (g[c]) { cnt++; if (cx < x0) x0 = cx; if (cx > x1) x1 = cx; if (cy < y0) y0 = cy; if (cy > y1) y1 = cy; }
                int[] nb = { c - 1, c + 1, c - gw, c + gw };
                for (int k = 0; k < 4; k++)
                {
                    int q = nb[k];
                    if (q < 0 || q >= gw * gh) continue;
                    if (k == 0 && cx == 0) continue;
                    if (k == 1 && cx == gw - 1) continue;
                    if (d[q] && lab[q] == 0) { lab[q] = nl; st.Push(q); }
                }
            }
            if (cnt >= minCount)
                boxes.Add(new int[] { x0 * B, (gh - 1 - y1) * B, (x1 - x0 + 1) * B, (y1 - y0 + 1) * B, cnt });
        }

        boxes.Sort((a, b) =>
        {
            int ra = a[1] / 40, rb = b[1] / 40;
            return ra != rb ? ra.CompareTo(rb) : a[0].CompareTo(b[0]);
        });
        return boxes;
    }

    // draws every piece with an id so frames can be picked by number
    public static string Overlay(string sheet, int dilate, int minCount)
    {
        List<int[]> boxes = Components(sheet, dilate, minCount);
        GameObject old = GameObject.Find("TMP_Ov");
        if (old != null) Object.DestroyImmediate(old);
        GameObject root = new GameObject("TMP_Ov");
        root.transform.position = new Vector3(0, -800, 0);
        Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        StringBuilder sb = new StringBuilder();

        for (int i = 0; i < boxes.Count; i++)
        {
            int[] b = boxes[i];
            sb.AppendLine(i + ": " + b[0] + "," + b[1] + " " + b[2] + "x" + b[3]);
            float x0 = b[0] / 100f, x1 = (b[0] + b[2]) / 100f;
            float yT = (1024 - b[1]) / 100f, yB = (1024 - b[1] - b[3]) / 100f;

            GameObject go = new GameObject("b" + i);
            go.transform.SetParent(root.transform, false);
            LineRenderer lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.positionCount = 5;
            lr.SetPositions(new Vector3[] { new Vector3(x0, yB), new Vector3(x1, yB), new Vector3(x1, yT), new Vector3(x0, yT), new Vector3(x0, yB) });
            lr.startWidth = lr.endWidth = 0.012f;
            lr.material = new Material(Shader.Find("Sprites/Default"));
            lr.startColor = lr.endColor = Color.yellow;
            lr.sortingOrder = 50;

            GameObject t = new GameObject("t" + i);
            t.transform.SetParent(root.transform, false);
            t.transform.localPosition = new Vector3(x0, yT, 0);
            TextMesh tm = t.AddComponent<TextMesh>();
            tm.text = i.ToString();
            tm.font = f;
            tm.characterSize = 0.07f;
            tm.fontSize = 40;
            tm.color = Color.green;
            tm.anchor = TextAnchor.LowerLeft;
            MeshRenderer mr = t.GetComponent<MeshRenderer>();
            mr.sharedMaterial = f.material;
            mr.sortingOrder = 60;
        }
        return sb.ToString();
    }

    public static void Look(string sheet, float x0, float y0, float zoom)
    {
        GameObject root = GameObject.Find("TMPS");
        if (root == null) { root = new GameObject("TMPS"); root.transform.position = new Vector3(0, -800, 0); }
        foreach (Transform c in root.transform) c.gameObject.SetActive(false);
        Transform s = root.transform.Find(sheet);
        if (s == null)
        {
            Texture2D t = AssetDatabase.LoadAssetAtPath<Texture2D>(SheetPath(sheet));
            GameObject go = new GameObject(sheet);
            go.transform.SetParent(root.transform, false);
            go.AddComponent<SpriteRenderer>().sprite = Sprite.Create(t, new Rect(0, 0, t.width, t.height), Vector2.zero, 100f);
            s = go.transform;
        }
        s.gameObject.SetActive(true);

        GameObject cam = GameObject.Find("TMP_Cam");
        if (cam == null)
        {
            cam = new GameObject("TMP_Cam");
            Camera cc = cam.AddComponent<Camera>();
            cc.orthographic = true;
            cc.backgroundColor = new Color(0.35f, 0.35f, 0.4f);
            cc.clearFlags = CameraClearFlags.SolidColor;
        }
        Camera c2 = cam.GetComponent<Camera>();
        float viewH = 432f / zoom * (zoom / 2f) / 1f;
        float h = 864f / zoom;               // tex pixels shown vertically
        float w = 1536f / zoom;
        c2.orthographicSize = h / 200f;
        cam.transform.position = new Vector3((x0 + w / 2f) / 100f, -800 + (1024 - (y0 + h / 2f)) / 100f, -10);
    }

    public static void Clear()
    {
        foreach (string n in new string[] { "TMPS", "TMP_Cam", "TMP_Ov" })
        {
            GameObject g = GameObject.Find(n);
            if (g != null) Object.DestroyImmediate(g);
        }
    }
}
