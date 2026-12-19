using UnityEngine;

// =============================================================
// SKILL HUD  -  the bottom-left panel with BERSERKER MODE, GUARD and TORNADO STRIKE
//
// Everything is drawn in code (no pictures needed): glowing cards, icons, segmented berserker
// gauge, shimmering bars, embers while berserker is on and a red screen vignette.
// It is installed automatically in every level that has the warrior.
// Set PlayerSkillHud.Enabled = false to get the old plain text back.
// =============================================================
public class PlayerSkillHud : MonoBehaviour
{
    public static bool Enabled = true;

    // true = the small icon strip; false = the bigger cards
    public static bool Minimal = false;

    // ---------- pictures made in code ----------
    private static Texture2D white, glowTex, vignetteTex, shineTex, rampTex;
    private static Texture2D cardTex, iconFlame, iconShield, iconTornado, iconSkull;
    private static Texture2D picGuard, picTornado, picBerserker, picGuardB, picTornadoN, picKnightN;   // real sprite pictures (Resources/WarriorHud)
    private static GUIStyle cardStyle, titleStyle, statusStyle, keyStyle, nameStyle;

    private static Texture2D NewTex(int w, int h)
    {
        Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        t.filterMode = FilterMode.Bilinear;
        t.wrapMode = TextureWrapMode.Clamp;
        t.hideFlags = HideFlags.HideAndDontSave;
        return t;
    }

    private static float Smooth(float a, float b, float x)
    {
        float t = Mathf.Clamp01((x - a) / (b - a));
        return t * t * (3f - 2f * t);
    }

    private static void BuildTextures()
    {
        if (white != null)
            return;

        white = NewTex(2, 2);
        white.SetPixels(new Color[] { Color.white, Color.white, Color.white, Color.white });
        white.Apply();

        // soft round glow
        glowTex = NewTex(64, 64);
        for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(32f, 32f)) / 32f;
                float a = Mathf.Clamp01(1f - d);
                glowTex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
        glowTex.Apply();

        // screen-edge vignette (clear in the middle)
        vignetteTex = NewTex(128, 128);
        for (int y = 0; y < 128; y++)
            for (int x = 0; x < 128; x++)
            {
                float dx = (x + 0.5f) / 128f * 2f - 1f, dy = (y + 0.5f) / 128f * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy) / 1.414f;
                vignetteTex.SetPixel(x, y, new Color(1f, 1f, 1f, Smooth(0.45f, 1f, d)));
            }
        vignetteTex.Apply();

        // light streak used for the shimmer that runs over the bars
        shineTex = NewTex(64, 4);
        for (int y = 0; y < 4; y++)
            for (int x = 0; x < 64; x++)
            {
                float u = Mathf.Abs((x + 0.5f) / 64f - 0.5f) * 2f;
                shineTex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Clamp01(1f - u), 1.6f)));
            }
        shineTex.Apply();

        // 0 -> 1 ramp (to blend two colours along a bar)
        rampTex = NewTex(64, 2);
        for (int y = 0; y < 2; y++)
            for (int x = 0; x < 64; x++)
                rampTex.SetPixel(x, y, new Color(1f, 1f, 1f, (x + 0.5f) / 64f));
        rampTex.Apply();

        // rounded rectangle (9-sliced by the card style)
        cardTex = NewTex(32, 32);
        float r = 11f;
        for (int y = 0; y < 32; y++)
            for (int x = 0; x < 32; x++)
            {
                float px = Mathf.Abs(x + 0.5f - 16f) - (16f - r);
                float py = Mathf.Abs(y + 0.5f - 16f) - (16f - r);
                float d = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) + Mathf.Max(py, 0f) * Mathf.Max(py, 0f)) + Mathf.Min(Mathf.Max(px, py), 0f) - r;
                cardTex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - d)));
            }
        cardTex.Apply();

        iconFlame = MakeIcon(0);
        iconShield = MakeIcon(1);
        iconTornado = MakeIcon(2);
        iconSkull = MakeIcon(3);
        picGuard = Resources.Load<Texture2D>("WarriorHud/HudGuard");
        picTornado = Resources.Load<Texture2D>("WarriorHud/HudTornado");
        picBerserker = Resources.Load<Texture2D>("WarriorHud/HudBerserker");
        picGuardB = Resources.Load<Texture2D>("WarriorHud/HudGuardB");
        picTornadoN = Resources.Load<Texture2D>("WarriorHud/HudTornadoN");
        picKnightN = Resources.Load<Texture2D>("WarriorHud/HudKnightN");
    }

    // 0 = flame, 1 = shield, 2 = tornado.  Alpha is the shape, so GUI.color paints it.
    private static Texture2D MakeIcon(int kind)
    {
        const int N = 96;
        Texture2D t = NewTex(N, N);

        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float u = (x + 0.5f) / N;
                float v = 1f - (y + 0.5f) / N;      // v = 0 at the top
                float a = 0f;

                if (kind == 0)          // flame: dim outer, bright inner
                {
                    a = Flame(u, v, 0.5f, 0.06f, 0.66f, 0.30f, 0.07f) * 0.62f;
                    a = Mathf.Max(a, Flame(u, v, 0.52f, 0.34f, 0.74f, 0.15f, 0.04f));
                }
                else if (kind == 1)     // shield: bright rim, darker plate, bright emblem
                {
                    float outer = Shield(u, v, 1f);
                    float inner = Shield(u, v, 0.74f);
                    float emblem = Mathf.Clamp01(1f - (Mathf.Abs(u - 0.5f) / 0.09f + Mathf.Abs(v - 0.46f) / 0.17f));
                    a = outer * 0.95f - inner * 0.50f;
                    a = Mathf.Max(a, emblem);
                }
                else if (kind == 3)     // skull: round head, jaw, dark eye sockets and nose
                {
                    float head = Mathf.Clamp01(1f - (Mathf.Pow((u - 0.5f) / 0.34f, 2f) + Mathf.Pow((v - 0.40f) / 0.31f, 2f))) * 4f;
                    float jaw = (Mathf.Abs(u - 0.5f) < 0.19f && v > 0.56f && v < 0.86f) ? 1f : 0f;
                    float teeth = (jaw > 0f && v > 0.74f && Mathf.Repeat((u - 0.31f) * 18f, 1f) < 0.16f) ? 1f : 0f;
                    a = Mathf.Clamp01(Mathf.Max(head, jaw));
                    float e1 = Vector2.Distance(new Vector2(u, v), new Vector2(0.38f, 0.45f)), e2 = Vector2.Distance(new Vector2(u, v), new Vector2(0.62f, 0.45f));
                    float eyes = Mathf.Clamp01((0.095f - Mathf.Min(e1, e2)) / 0.02f);
                    float nose = (Mathf.Abs(u - 0.5f) < (v - 0.55f) * 0.5f && v > 0.55f && v < 0.64f) ? 1f : 0f;
                    a = Mathf.Clamp01(a - eyes - nose - teeth * 0.8f);
                }
                else                    // tornado: five narrowing swirls
                {
                    for (int i = 0; i < 5; i++)
                    {
                        float cy = 0.17f + i * 0.17f;
                        float hw = 0.42f - i * 0.075f;
                        float cx = 0.5f + ((i % 2 == 0) ? 0.05f : -0.05f);
                        float e = ((u - cx) / hw) * ((u - cx) / hw) + ((v - cy) / 0.07f) * ((v - cy) / 0.07f);
                        float edge = Mathf.Clamp01((1f - e) * 3f);
                        a = Mathf.Max(a, edge * (1f - i * 0.1f));
                    }
                }

                t.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(a)));
            }

        t.Apply();
        return t;
    }

    // soft-edged teardrop flame: a round bottom and a tip that leans to the right
    private static float Flame(float u, float v, float cx, float tipV, float baseV, float rad, float soft)
    {
        float d1 = Vector2.Distance(new Vector2(u, v), new Vector2(cx, baseV)) - rad;      // round bottom
        float s = Mathf.Clamp01((v - tipV) / (baseV - tipV));
        float tipX = Mathf.Lerp(cx + 0.10f, cx, s);
        float half = rad * Mathf.Pow(s, 1.25f);
        float d2 = (Mathf.Abs(u - tipX) - half);
        if (v < tipV || v > baseV) d2 = 1f;
        float d = Mathf.Min(d1, d2);
        return Mathf.Clamp01(0.5f - d / soft);
    }

    private static float Shield(float u, float v, float k)
    {
        float cy = 0.47f;
        float vv = cy + (v - cy) / k, uu = 0.5f + (u - 0.5f) / k;
        if (vv < 0.08f || vv > 0.95f) return 0f;
        float hw = 0.40f;
        if (vv > 0.50f)
            hw = 0.40f * (1f - Mathf.Pow((vv - 0.50f) / 0.45f, 1.7f));
        float d = Mathf.Abs(uu - 0.5f) - hw;
        // a little notch in the top edge
        if (vv < 0.16f && Mathf.Abs(uu - 0.5f) < 0.10f) d = Mathf.Max(d, (0.16f - vv) * 4f - 0.05f);
        return Mathf.Clamp01(0.5f - d / 0.02f);
    }

    private static void BuildStyles()
    {
        if (cardStyle != null)
            return;

        cardStyle = new GUIStyle();
        cardStyle.normal.background = cardTex;
        cardStyle.border = new RectOffset(12, 12, 12, 12);

        titleStyle = new GUIStyle(GUI.skin.label);
        titleStyle.fontStyle = FontStyle.Bold;
        titleStyle.alignment = TextAnchor.MiddleLeft;
        titleStyle.clipping = TextClipping.Overflow;
        titleStyle.wordWrap = false;

        statusStyle = new GUIStyle(titleStyle);
        statusStyle.alignment = TextAnchor.MiddleRight;

        keyStyle = new GUIStyle(titleStyle);
        keyStyle.alignment = TextAnchor.MiddleCenter;

        nameStyle = new GUIStyle(titleStyle);
        nameStyle.alignment = TextAnchor.UpperCenter;
    }

    // ---------- drawing helpers ----------
    private float s;
    private float t;

    private void Fill(Rect r, Color c)
    {
        GUI.color = c;
        GUI.DrawTexture(r, white);
    }

    private void Round(Rect r, Color c)
    {
        GUI.color = c;
        GUI.Box(r, GUIContent.none, cardStyle);
    }

    private void Glow(Rect r, Color c)
    {
        GUI.color = c;
        GUI.DrawTexture(r, glowTex);
    }

    private void Text(GUIStyle style, Rect r, string text, Color c, int size)
    {
        style.fontSize = Mathf.Max(8, size);
        Color keep = style.normal.textColor;
        GUI.color = Color.white;
        style.normal.textColor = new Color(0f, 0f, 0f, 0.85f * c.a);
        GUI.Label(new Rect(r.x + 1.5f * s, r.y + 1.5f * s, r.width, r.height), text, style);
        style.normal.textColor = c;
        GUI.Label(r, text, style);
        style.normal.textColor = keep;
    }

    // a bar: dark well, coloured fill that blends colour A -> B, top shine and a moving shimmer
    private void Bar(Rect r, float frac, Color a, Color b, float shimmerSpeed, float shimmerAlpha)
    {
        Fill(new Rect(r.x - 1.5f * s, r.y - 1.5f * s, r.width + 3f * s, r.height + 3f * s), new Color(0f, 0f, 0f, 0.9f));
        Fill(r, new Color(0.10f, 0.08f, 0.10f, 1f));

        frac = Mathf.Clamp01(frac);

        if (frac <= 0.001f)
            return;

        Rect f = new Rect(r.x, r.y, r.width * frac, r.height);
        Fill(f, a);
        GUI.color = b;
        GUI.DrawTexture(f, rampTex);

        Fill(new Rect(f.x, f.y, f.width, f.height * 0.42f), new Color(1f, 1f, 1f, 0.20f));
        Fill(new Rect(f.x, f.yMax - f.height * 0.18f, f.width, f.height * 0.18f), new Color(0f, 0f, 0f, 0.25f));

        if (shimmerAlpha > 0f)
        {
            GUI.BeginClip(f);
            float p = Mathf.Repeat(t * shimmerSpeed, 1.6f) - 0.3f;
            float sw = Mathf.Max(f.width * 0.35f, 22f * s);
            GUI.color = new Color(1f, 1f, 1f, shimmerAlpha);
            GUI.DrawTexture(new Rect(p * f.width - sw * 0.5f, 0f, sw, f.height), shineTex);
            GUI.EndClip();
        }
    }

    private struct CardInfo
    {
        public Color accent;
        public float glow;          // 0..1 how strongly the card glows
        public string title;
        public Color titleColor;
        public string status;
        public Color statusColor;
        public Texture2D icon;
        public string key;
        public bool hot;            // icon bobs / flickers
        public Color bg;
    }

    // draws the frame of one card and returns the bar rectangle
    private Rect Card(float x, float y, float w, float h, CardInfo c)
    {
        Rect card = new Rect(x, y, w, h);

        if (c.glow > 0.01f)
            Glow(new Rect(x - 46f * s, y - 36f * s, w + 92f * s, h + 72f * s), new Color(c.accent.r, c.accent.g, c.accent.b, 0.65f * c.glow));

        // frame + body
        Round(new Rect(x - 2f * s, y - 2f * s, w + 4f * s, h + 4f * s), new Color(c.accent.r, c.accent.g, c.accent.b, Mathf.Lerp(0.55f, 1f, c.glow)));
        Round(card, c.bg);

        // top sheen and a thin accent line on the left
        Fill(new Rect(x + 8f * s, y + 3f * s, w - 16f * s, 1.5f * s), new Color(1f, 1f, 1f, 0.10f));

        // icon plate
        float plate = h - 20f * s;
        Rect pr = new Rect(x + 10f * s, y + 10f * s, plate, plate);
        Round(new Rect(pr.x - 1.5f * s, pr.y - 1.5f * s, pr.width + 3f * s, pr.height + 3f * s), new Color(c.accent.r, c.accent.g, c.accent.b, 0.85f));
        Round(pr, new Color(0.03f, 0.03f, 0.05f, 1f));
        Glow(new Rect(pr.x - 6f * s, pr.y - 6f * s, pr.width + 12f * s, pr.height + 12f * s), new Color(c.accent.r, c.accent.g, c.accent.b, 0.30f * (0.4f + c.glow)));

        float bob = c.hot ? Mathf.Sin(t * 9f) * 1.5f * s : 0f;
        float pulse = c.hot ? 1f + 0.06f * Mathf.Sin(t * 12f) : 1f;
        float isz = plate * 0.88f * pulse;
        Rect ir = new Rect(pr.center.x - isz * 0.5f, pr.center.y - isz * 0.5f + bob, isz, isz);
        GUI.color = Color.Lerp(new Color(c.accent.r, c.accent.g, c.accent.b, 1f), Color.white, 0.30f + c.glow * 0.30f);
        GUI.color = new Color(GUI.color.r, GUI.color.g, GUI.color.b, 1f);
        GUI.DrawTexture(ir, c.icon);

        // key cap, bottom-right of the plate
        if (!string.IsNullOrEmpty(c.key))
        {
        Rect kr = new Rect(pr.xMax - 19f * s, pr.yMax - 17f * s, 24f * s, 22f * s);
        Fill(new Rect(kr.x - 1.5f * s, kr.y - 1.5f * s, kr.width + 3f * s, kr.height + 3f * s), c.accent);
        Fill(kr, new Color(0.06f, 0.06f, 0.09f, 1f));
        Fill(new Rect(kr.x, kr.y, kr.width, kr.height * 0.4f), new Color(1f, 1f, 1f, 0.08f));
        Text(keyStyle, kr, c.key, Color.white, Mathf.RoundToInt(15f * s));
        }

        // texts
        float tx = pr.xMax + 14f * s;
        Rect titleRect = new Rect(tx, y + 8f * s, w - (tx - x) - 12f * s, 26f * s);
        Text(titleStyle, titleRect, c.title, c.titleColor, Mathf.RoundToInt(19f * s));
        Text(statusStyle, titleRect, c.status, c.statusColor, Mathf.RoundToInt(17f * s));

        return new Rect(tx, y + h - 30f * s, w - (tx - x) - 14f * s, 16f * s);
    }

    // ---------- the panel ----------
    private void OnGUI()
    {
        if (!Enabled || Time.timeScale <= 0f)
            return;

        BerserkerMode bm = BerserkerMode.Instance;

        if (bm == null)
            return;

        PlayerHealth health = bm.GetComponent<PlayerHealth>();

        if (health != null && health.IsDead())
            return;

        if (Event.current.type != EventType.Repaint)
            return;

        BuildTextures();
        BuildStyles();

        s = Screen.height / 1080f * 0.95f;
        t = Time.unscaledTime;

        PlayerGuard guard = bm.GetComponent<PlayerGuard>();
        PlayerSpecialAttack special = bm.GetComponent<PlayerSpecialAttack>();

        bool berserk = BerserkerMode.Active;
        float slow = 0.5f + 0.5f * Mathf.Sin(t * 4f);
        float fast = 0.5f + 0.5f * Mathf.Sin(t * 9f);

        // heroes with their own skill set (Spearman) draw their own bar; only the enemy counter is shared
        if (bm.GetComponent<HeroSkillRunner>() != null)
        {
            if (Minimal) DrawMinimalEnemies(fast); else DrawEnemies(bm, false, slow, fast);
            GUI.color = Color.white;
            return;
        }

        // red screen edges while berserker is on
        if (berserk)
        {
            GUI.color = new Color(0.9f, 0.04f, 0.02f, 0.20f + 0.12f * slow);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), vignetteTex);
        }

        if (!Minimal)
        {
            DrawStrip(bm, guard, special, berserk, slow, fast);
            DrawEnemies(bm, berserk, slow, fast);
            GUI.color = Color.white;
            return;
        }

        if (Minimal)
        {
            DrawMinimal(bm, guard, special, berserk, slow, fast);
            DrawMinimalEnemies(fast);
            GUI.color = Color.white;
            return;
        }

        float w = 344f * s, h = 66f * s, gap = 8f * s;
        float x = 22f * s;
        float y3 = Screen.height - 24f * s - h;         // tornado card (lowest)
        float y2 = y3 - gap - h;                        // guard
        float y1 = y2 - gap - h;                        // berserker mode (highest)

        DrawBerserker(bm, x, y1, w, h, berserk, slow, fast);

        if (guard != null)
            DrawGuard(guard, x, y2, w, h, slow, fast);

        if (special != null)
            DrawTornado(special, x, y3, w, h, berserk, slow, fast);

        DrawEnemies(bm, berserk, slow, fast);

        GUI.color = Color.white;
    }

// =====================================================================
    // STRIP LAYOUT (same look as the Spearman bar): square slots in a row, key letter top-left,
    // cooldown shade + number, name under each slot.  Q guard, E tornado strike, R berserker.
    // =====================================================================
    private void StripSlot(Rect r, Texture2D icon, string key, string label, Color acc, bool active, bool dim, float shade, string overlay, float meter, Color meterCol)
    {
        float k = Screen.height / 1080f;

        GUI.color = new Color(acc.r, acc.g, acc.b, active ? 1f : 0.8f);
        GUI.DrawTexture(new Rect(r.x - 2f * k, r.y - 2f * k, r.width + 4f * k, r.height + 4f * k), white);
        GUI.color = new Color(0.05f, 0.07f, 0.10f, 0.92f);
        GUI.DrawTexture(r, white);

        bool pic = icon == picGuard || icon == picTornado || icon == picBerserker || icon == picGuardB || icon == picTornadoN || icon == picKnightN;
        float isz = r.width * (pic ? 0.86f : 0.66f);
        Color ic = pic ? Color.white : Color.Lerp(acc, Color.white, 0.35f);
        GUI.color = new Color(ic.r, ic.g, ic.b, dim ? 0.35f : 1f);
        GUI.DrawTexture(new Rect(r.center.x - isz * 0.5f, r.center.y - isz * 0.5f, isz, isz), icon);

        if (meter >= 0f)
        {
            Rect m = new Rect(r.x + 6f * k, r.yMax - 10f * k, r.width - 12f * k, 5f * k);
            GUI.color = new Color(0f, 0f, 0f, 0.85f);
            GUI.DrawTexture(new Rect(m.x - 1f * k, m.y - 1f * k, m.width + 2f * k, m.height + 2f * k), white);
            GUI.color = meterCol;
            GUI.DrawTexture(new Rect(m.x, m.y, m.width * Mathf.Clamp01(meter), m.height), white);
        }

        if (shade > 0f)
        {
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, r.height * Mathf.Clamp01(shade)), white);
        }

        if (!string.IsNullOrEmpty(overlay))
            Text(keyStyle, r, overlay, Color.white, Mathf.RoundToInt(24f * k));

        Text(keyStyle, new Rect(r.x + 4f * k, r.y + 2f * k, 22f * k, 20f * k), key, Color.white, Mathf.RoundToInt(15f * k));
        Text(nameStyle, new Rect(r.x - 8f * k, r.yMax + 4f * k, r.width + 16f * k, 20f * k), label, acc, Mathf.RoundToInt(12f * k));
    }

    private void DrawStrip(BerserkerMode bm, PlayerGuard guard, PlayerSpecialAttack sp, bool berserk, float slow, float fast)
    {
        float k = Screen.height / 1080f;
        float size = 82f * k, gap = 12f * k;
        float x = 24f * k, y = Screen.height - 24f * k - size - 22f * k;
        int i = 0;

        // ----- Q  guard -----
        if (guard != null)
        {
            bool broken = guard.IsBroken, on = guard.IsActive;
            Color acc = broken ? Color.Lerp(new Color(0.7f, 0.12f, 0.1f), new Color(1f, 0.35f, 0.25f), fast) : new Color(0.35f, 0.75f, 1f);
            Color mc = broken ? new Color(0.9f, 0.2f, 0.15f) : (on ? new Color(0.6f, 0.95f, 1f) : new Color(0.25f, 0.65f, 1f));
            StripSlot(new Rect(x + i * (size + gap), y, size, size), (berserk && picGuardB != null) ? picGuardB : (picGuard != null ? picGuard : iconShield), "Q", "GUARD", acc, on, broken, 0f, broken ? "!" : null, guard.Meter01, mc);
            i++;
        }

        // ----- E  tornado strike -----
        if (sp != null)
        {
            bool casting = sp.IsCasting;
            float cd = sp.Cooldown01;
            bool ready = !casting && cd >= 0.999f;
            Color acc = berserk ? new Color(1f, 0.35f, 0.12f) : new Color(0.35f, 0.75f, 1f);
            string ov = ready || casting ? null : sp.CooldownRemaining.ToString("0.0");
            StripSlot(new Rect(x + i * (size + gap), y, size, size), (berserk ? picTornado : picTornadoN) != null ? (berserk ? picTornado : picTornadoN) : iconTornado, "E", berserk ? "TORNADO X2" : "TORNADO", acc, casting, !ready && !casting, (ready || casting) ? 0f : 1f - cd, ov, -1f, acc);
            i++;
        }

        // ----- R  berserker mode -----
        if (bm != null)
        {
            int need = Mathf.Max(1, bm.killsRequired);
            bool ready = bm.Ready;
            Color acc; float meter; string ov = null;

            if (berserk)
            {
                acc = Color.Lerp(Ember, new Color(1f, 0.2f, 0.08f), fast);
                meter = bm.Infinite ? 1f : bm.TimeLeft / Mathf.Max(0.01f, bm.TotalTime);
                ov = bm.Infinite ? "INF" : Mathf.CeilToInt(bm.TimeLeft).ToString();
            }
            else if (ready)
            {
                acc = Color.Lerp(Ember, Gold, fast);
                meter = 1f;
            }
            else
            {
                acc = Color.Lerp(new Color(0.55f, 0.10f, 0.10f), Crimson, bm.Energy / (float)need);
                meter = bm.Energy / (float)need;
                ov = bm.Energy + "/" + need;
            }

            Rect r = new Rect(x + i * (size + gap), y, size, size);
            StripSlot(r, (berserk ? picBerserker : picKnightN) != null ? (berserk ? picBerserker : picKnightN) : iconFlame, "R", "BERSERKER", acc, berserk || ready, !berserk && !ready, 0f, ov, meter, berserk ? Ember : (ready ? Gold : Crimson));
            if (berserk) DrawEmbers(r.x - 6f * k, r.y, r.width + 12f * k, r.height);
        }
    }


    private static readonly Color Crimson = new Color(0.85f, 0.08f, 0.06f);
    private static readonly Color Ember = new Color(1f, 0.45f, 0.08f);
    private static readonly Color Gold = new Color(1f, 0.85f, 0.35f);

    // =====================================================================
    // MINIMAL LAYOUT: three small icon slots, a thin bar under each, almost no text
    // =====================================================================
    private void Slot(Rect r, Texture2D icon, string key, Color acc, float glow, bool hot, string overlay, float iconAlpha)
    {
        if (glow > 0.01f)
            Glow(new Rect(r.x - 16f * s, r.y - 16f * s, r.width + 32f * s, r.height + 32f * s), new Color(acc.r, acc.g, acc.b, 0.55f * glow));

        Round(new Rect(r.x - 1.5f * s, r.y - 1.5f * s, r.width + 3f * s, r.height + 3f * s), new Color(acc.r, acc.g, acc.b, Mathf.Lerp(0.55f, 1f, glow)));
        Round(r, new Color(0.04f, 0.04f, 0.06f, 0.82f));

        float pulse = hot ? 1f + 0.05f * Mathf.Sin(t * 9f) : 1f;
        float isz = r.width * 0.60f * pulse;
        Color ic = Color.Lerp(acc, Color.white, 0.30f);
        GUI.color = new Color(ic.r, ic.g, ic.b, iconAlpha);
        GUI.DrawTexture(new Rect(r.center.x - isz * 0.5f, r.center.y - isz * 0.5f, isz, isz), icon);

        Text(keyStyle, new Rect(r.x + 2f * s, r.y, 15f * s, 15f * s), key, new Color(1f, 1f, 1f, 0.75f), Mathf.RoundToInt(11f * s));

        if (!string.IsNullOrEmpty(overlay))
            Text(keyStyle, r, overlay, Color.white, Mathf.RoundToInt(16f * s));
    }

    private void DrawMinimal(BerserkerMode bm, PlayerGuard guard, PlayerSpecialAttack sp, bool berserk, float slow, float fast)
    {
        float sz = 54f * s, gap = 12f * s;
        float x0 = 20f * s;
        float y0 = Screen.height - 20f * s - sz - 9f * s;

        // ----- berserker (R) -----
        int need = Mathf.Max(1, bm.killsRequired);
        bool ready = bm.Ready;
        float pulse = bm.CollectPulse > 0f ? bm.CollectPulse / 0.35f : 0f;
        Color acc; float glow; string overlay = null;

        if (berserk)
        {
            acc = Color.Lerp(Ember, new Color(1f, 0.2f, 0.08f), fast); glow = 0.7f + 0.3f * fast;
            overlay = bm.Infinite ? "INF" : Mathf.CeilToInt(bm.TimeLeft).ToString();
        }
        else if (ready) { acc = Color.Lerp(Ember, Gold, fast); glow = 0.5f + 0.5f * fast; }
        else { acc = Color.Lerp(new Color(0.55f, 0.10f, 0.10f), Crimson, bm.Energy / (float)need); glow = Mathf.Clamp01(pulse) * 0.8f; }

        Rect r1 = new Rect(x0, y0, sz, sz);
        Slot(r1, iconFlame, "R", acc, glow, berserk || ready, overlay, berserk ? 0.45f : 1f);

        Rect under = new Rect(r1.x, r1.yMax + 5f * s, r1.width, 4f * s);

        if (berserk)
        {
            float frac = bm.Infinite ? 1f : bm.TimeLeft / Mathf.Max(0.01f, bm.TotalTime);
            Bar(under, frac, new Color(0.85f, 0.06f, 0.04f), new Color(1f, 0.78f, 0.25f), 1.1f, 0.5f);
            DrawEmbers(r1.x - 6f * s, r1.y, r1.width + 12f * s, r1.height);
        }
        else
        {
            float pg = 2f * s, pw = (under.width - pg * (need - 1)) / need;
            for (int i = 0; i < need; i++)
            {
                Rect pr = new Rect(under.x + i * (pw + pg), under.y, pw, under.height);
                Fill(new Rect(pr.x - 1f * s, pr.y - 1f * s, pr.width + 2f * s, pr.height + 2f * s), new Color(0f, 0f, 0f, 0.85f));
                Fill(pr, new Color(0.18f, 0.08f, 0.08f, 1f));
                if (i >= bm.Energy) continue;
                Color col = Color.Lerp(new Color(0.85f, 0.08f, 0.05f), Ember, need > 1 ? i / (float)(need - 1) : 1f);
                if (ready) col = Color.Lerp(col, Gold, fast);
                if (i == bm.Energy - 1 && pulse > 0f) col = Color.Lerp(col, Color.white, pulse);
                Fill(pr, col);
            }
        }

        // ----- guard (Q) -----
        if (guard != null)
        {
            bool broken = guard.IsBroken, on = guard.IsActive;
            Color good = new Color(0.35f, 0.85f, 1f), baseCol = new Color(1f, 0.80f, 0.30f);
            Color ga = broken ? Color.Lerp(new Color(0.7f, 0.12f, 0.1f), new Color(1f, 0.35f, 0.25f), fast) : (on ? good : baseCol);
            Rect r2 = new Rect(x0 + (sz + gap), y0, sz, sz);
            Slot(r2, iconShield, "Q", ga, on ? 0.7f + 0.3f * slow : (broken ? 0.5f * fast : 0.12f), on, broken ? "!" : null, broken ? 0.4f : 1f);
            Color a2 = broken ? new Color(0.75f, 0.12f, 0.1f) : (on ? new Color(0.15f, 0.55f, 0.85f) : new Color(0.9f, 0.55f, 0.12f));
            Color b2 = broken ? new Color(1f, 0.4f, 0.3f) : (on ? new Color(0.6f, 0.95f, 1f) : new Color(1f, 0.9f, 0.45f));
            Bar(new Rect(r2.x, r2.yMax + 5f * s, r2.width, 4f * s), guard.Meter01, a2, b2, on ? 0.9f : 0.45f, broken ? 0f : 0.3f);
        }

        // ----- tornado strike (E) -----
        if (sp != null)
        {
            bool casting = sp.IsCasting; float cd = sp.Cooldown01; bool tready = !casting && cd >= 0.999f;
            Color cool = new Color(0.30f, 0.80f, 1f), hotCol = new Color(1f, 0.30f, 0.12f), main = berserk ? hotCol : cool;
            Color ta = casting ? Color.Lerp(main, Color.white, fast * 0.5f) : main;
            Rect r3 = new Rect(x0 + 2f * (sz + gap), y0, sz, sz);
            string ov = (!casting && !tready) ? sp.CooldownRemaining.ToString("0.0") : (berserk && tready ? "x2" : null);
            Slot(r3, iconTornado, "E", ta, casting ? 1f : (tready ? 0.3f + 0.3f * slow : 0f), casting || tready, ov, (!casting && !tready) ? 0.35f : 1f);
            Color a3 = berserk ? new Color(0.8f, 0.07f, 0.05f) : new Color(0.08f, 0.40f, 0.85f);
            Color b3 = berserk ? new Color(1f, 0.65f, 0.2f) : new Color(0.55f, 0.95f, 1f);
            Bar(new Rect(r3.x, r3.yMax + 5f * s, r3.width, 4f * s), casting ? 1f : cd, a3, b3, tready ? 1f : 0.5f, tready ? 0.5f : 0.2f);
        }
    }

    // a tiny skull + number at the top centre
    private void DrawMinimalEnemies(float fast)
    {
        bool open = Time.unscaledTime < FinishPoint.UnlockedUntil;

        if (!FinishPoint.CounterActive || (FinishPoint.EnemiesLeft <= 0 && !open))
            return;

        int left = FinishPoint.EnemiesLeft, total = Mathf.Max(1, FinishPoint.EnemiesTotal);
        bool few = left > 0 && left <= 3;
        Color acc = open ? new Color(0.35f, 1f, 0.55f) : (few ? Color.Lerp(Ember, Gold, fast) : new Color(0.9f, 0.18f, 0.12f));

        float w = 104f * s, h = 38f * s;
        Rect r = new Rect(Screen.width * 0.5f - w * 0.5f, 16f * s, w, h);

        if (few || open)
            Glow(new Rect(r.x - 14f * s, r.y - 14f * s, r.width + 28f * s, r.height + 28f * s), new Color(acc.r, acc.g, acc.b, 0.45f * (0.5f + 0.5f * fast)));

        Round(new Rect(r.x - 1.5f * s, r.y - 1.5f * s, r.width + 3f * s, r.height + 3f * s), new Color(acc.r, acc.g, acc.b, 0.85f));
        Round(r, new Color(0.05f, 0.03f, 0.04f, 0.85f));

        float isz = h * 0.66f;
        GUI.color = Color.Lerp(acc, Color.white, 0.25f);
        GUI.DrawTexture(new Rect(r.x + 8f * s, r.center.y - isz * 0.5f, isz, isz), iconSkull);

        Text(keyStyle, new Rect(r.x + 8f * s + isz, r.y, r.width - isz - 14f * s, r.height), open ? "OPEN" : left.ToString(), open ? acc : Color.white, Mathf.RoundToInt((open ? 15f : 19f) * s));

        float cleared = open ? 1f : 1f - Mathf.Clamp01(left / (float)total);
        Bar(new Rect(r.x + 4f * s, r.yMax + 5f * s, r.width - 8f * s, 3f * s), cleared, new Color(0.7f, 0.07f, 0.05f), open ? new Color(0.6f, 1f, 0.7f) : (few ? Gold : Ember), 0.8f, 0.3f);
    }

    // ---------- ENEMIES LEFT (top centre) ----------
    private void DrawEnemies(BerserkerMode bm, bool berserk, float slow, float fast)
    {
        bool open = Time.unscaledTime < FinishPoint.UnlockedUntil;

        if (!FinishPoint.CounterActive || (FinishPoint.EnemiesLeft <= 0 && !open))
            return;

        int left = FinishPoint.EnemiesLeft;
        int total = Mathf.Max(1, FinishPoint.EnemiesTotal);
        bool few = left > 0 && left <= 3;

        CardInfo c = new CardInfo();
        c.icon = iconSkull;
        c.key = "";
        c.hot = few;
        c.title = open ? "EXIT OPEN" : "ENEMIES LEFT";
        c.titleColor = Color.white;
        c.bg = new Color(0.07f, 0.03f, 0.04f, 0.90f);

        Color red = new Color(0.9f, 0.18f, 0.12f);
        Color green = new Color(0.35f, 1f, 0.55f);

        if (open)
        {
            c.accent = green; c.glow = 0.7f + 0.3f * fast; c.status = "GO!"; c.statusColor = green;
        }
        else if (few)
        {
            c.accent = Color.Lerp(Ember, Gold, fast); c.glow = 0.5f + 0.4f * fast; c.status = left.ToString(); c.statusColor = Gold;
        }
        else
        {
            c.accent = red; c.glow = 0.12f; c.status = left.ToString(); c.statusColor = new Color(1f, 0.72f, 0.62f);
        }

        float w = 300f * s, h = 66f * s;
        float x = Screen.width - w - 24f * s;
        float y = 16f * s;

        Rect bar = Card(x, y, w, h, c);

        // fills up as the level is cleared
        float cleared = open ? 1f : 1f - Mathf.Clamp01(left / (float)total);
        Bar(bar, cleared, open ? new Color(0.1f, 0.6f, 0.3f) : new Color(0.7f, 0.07f, 0.05f), open ? new Color(0.6f, 1f, 0.7f) : (few ? Gold : Ember), 0.8f, 0.4f);
    }

    // ---------- BERSERKER MODE ----------
    private void DrawBerserker(BerserkerMode bm, float x, float y, float w, float h, bool active, float slow, float fast)
    {
        int need = Mathf.Max(1, bm.killsRequired);
        bool ready = bm.Ready;
        float pulse = bm.CollectPulse > 0f ? bm.CollectPulse / 0.35f : 0f;

        CardInfo c = new CardInfo();
        c.icon = iconFlame;
        c.key = "R";
        c.hot = active || ready;
        c.title = "BERSERKER MODE";
        c.titleColor = Color.white;
        c.bg = new Color(0.07f, 0.02f, 0.03f, 0.90f);

        if (active)
        {
            c.accent = Color.Lerp(Ember, new Color(1f, 0.2f, 0.08f), fast);
            c.glow = 0.75f + 0.25f * fast;
            c.status = bm.Infinite ? "INFINITE" : Mathf.CeilToInt(bm.TimeLeft) + "s";
            c.statusColor = Color.Lerp(new Color(1f, 0.55f, 0.2f), Gold, fast);
            c.bg = new Color(0.12f, 0.03f, 0.02f, 0.92f);
        }
        else if (ready)
        {
            c.accent = Color.Lerp(Ember, Gold, fast);
            c.glow = 0.55f + 0.45f * fast;
            c.status = "PRESS R!";
            c.statusColor = Color.Lerp(new Color(1f, 0.5f, 0.2f), Gold, fast);
        }
        else
        {
            c.accent = Color.Lerp(new Color(0.55f, 0.10f, 0.10f), Crimson, Mathf.Clamp01(bm.Energy / (float)need));
            c.glow = Mathf.Clamp01(pulse);
            c.status = bm.Energy + " / " + need;
            c.statusColor = new Color(1f, 0.62f, 0.52f);
        }

        Rect bar = Card(x, y, w, h, c);

        if (active)
        {
            float frac = bm.Infinite ? 1f : bm.TimeLeft / Mathf.Max(0.01f, bm.TotalTime);
            Bar(bar, frac, new Color(0.85f, 0.06f, 0.04f), new Color(1f, 0.78f, 0.25f), 1.1f, 0.55f);
            DrawEmbers(x, y, w, h);
            return;
        }

        // five energy cells
        float cellGap = 5f * s;
        float cw = (bar.width - cellGap * (need - 1)) / need;

        for (int i = 0; i < need; i++)
        {
            Rect cr = new Rect(bar.x + i * (cw + cellGap), bar.y, cw, bar.height);
            Fill(new Rect(cr.x - 1.5f * s, cr.y - 1.5f * s, cr.width + 3f * s, cr.height + 3f * s), new Color(0f, 0f, 0f, 0.9f));
            Fill(cr, new Color(0.16f, 0.07f, 0.07f, 1f));

            if (i >= bm.Energy)
                continue;

            float k = need > 1 ? i / (float)(need - 1) : 1f;
            Color col = Color.Lerp(new Color(0.8f, 0.07f, 0.05f), Ember, k);

            if (ready)
                col = Color.Lerp(col, Gold, fast);

            if (i == bm.Energy - 1 && pulse > 0f)
                col = Color.Lerp(col, Color.white, pulse);

            Glow(new Rect(cr.x - 8f * s, cr.y - 10f * s, cr.width + 16f * s, cr.height + 20f * s), new Color(col.r, col.g, col.b, ready ? 0.55f : 0.30f));
            Fill(cr, col);
            Fill(new Rect(cr.x, cr.y, cr.width, cr.height * 0.42f), new Color(1f, 1f, 1f, 0.28f));

            GUI.BeginClip(cr);
            float p = Mathf.Repeat(t * (ready ? 1.6f : 0.7f) + i * 0.17f, 1.6f) - 0.3f;
            GUI.color = new Color(1f, 1f, 1f, ready ? 0.7f : 0.35f);
            GUI.DrawTexture(new Rect(p * cr.width - cr.width * 0.4f, 0f, cr.width * 0.8f, cr.height), shineTex);
            GUI.EndClip();
        }
    }

    // little sparks that rise out of the card while berserker is on
    private void DrawEmbers(float x, float y, float w, float h)
    {
        for (int i = 0; i < 20; i++)
        {
            float seed = i * 0.6180339f;
            float life = Mathf.Repeat(t * (0.35f + 0.25f * Mathf.Repeat(seed * 7f, 1f)) + seed, 1f);
            float px = x + w * Mathf.Repeat(seed * 3.7f, 1f) + Mathf.Sin(t * 2f + i) * 6f * s;
            float py = y + h * 0.9f - life * h * 1.5f;
            float a = (1f - life) * Mathf.Clamp01(life * 6f);
            float sz = (7f + 8f * Mathf.Repeat(seed * 5f, 1f)) * s * (1f - life * 0.5f);
            GUI.color = new Color(1f, Mathf.Lerp(0.8f, 0.2f, life), 0.1f, a);
            GUI.DrawTexture(new Rect(px - sz * 0.5f, py - sz * 0.5f, sz, sz), glowTex);
        }
    }

    // ---------- GUARD ----------
    private void DrawGuard(PlayerGuard guard, float x, float y, float w, float h, float slow, float fast)
    {
        bool broken = guard.IsBroken;
        bool on = guard.IsActive;

        CardInfo c = new CardInfo();
        c.icon = iconShield;
        c.key = "Q";
        c.hot = on;
        c.title = "GUARD";
        c.titleColor = Color.white;
        c.bg = new Color(0.04f, 0.05f, 0.09f, 0.90f);

        Color baseCol = new Color(1f, 0.80f, 0.30f);
        Color good = new Color(0.35f, 0.85f, 1f);

        if (broken)
        {
            c.accent = Color.Lerp(new Color(0.7f, 0.12f, 0.1f), new Color(1f, 0.35f, 0.25f), fast);
            c.glow = 0.5f * fast;
            c.status = "BROKEN";
            c.statusColor = new Color(1f, 0.4f, 0.3f, 0.6f + 0.4f * fast);
        }
        else if (on)
        {
            c.accent = good;
            c.glow = 0.7f + 0.3f * slow;
            c.status = "GUARDING";
            c.statusColor = good;
        }
        else
        {
            c.accent = baseCol;
            c.glow = 0.15f;
            c.status = "READY";
            c.statusColor = baseCol;
        }

        Rect bar = Card(x, y, w, h, c);

        Color a = broken ? new Color(0.75f, 0.12f, 0.1f) : (on ? new Color(0.15f, 0.55f, 0.85f) : new Color(0.9f, 0.55f, 0.12f));
        Color b = broken ? new Color(1f, 0.4f, 0.3f) : (on ? new Color(0.6f, 0.95f, 1f) : new Color(1f, 0.9f, 0.45f));
        Bar(bar, guard.Meter01, a, b, on ? 0.9f : 0.45f, broken ? 0f : 0.35f);

        // tick marks every 25 %
        for (int i = 1; i < 4; i++)
            Fill(new Rect(bar.x + bar.width * i * 0.25f - 0.5f * s, bar.y, 1f * s, bar.height), new Color(0f, 0f, 0f, 0.45f));
    }

    // ---------- TORNADO STRIKE ----------
    private void DrawTornado(PlayerSpecialAttack sp, float x, float y, float w, float h, bool berserk, float slow, float fast)
    {
        bool casting = sp.IsCasting;
        float cd = sp.Cooldown01;
        bool ready = !casting && cd >= 0.999f;

        Color cool = new Color(0.30f, 0.80f, 1f);
        Color hotCol = new Color(1f, 0.30f, 0.12f);
        Color main = berserk ? hotCol : cool;

        CardInfo c = new CardInfo();
        c.icon = iconTornado;
        c.key = "E";
        c.hot = casting || ready;
        c.title = berserk ? "TORNADO  x2" : "TORNADO STRIKE";
        c.titleColor = berserk ? new Color(1f, 0.75f, 0.55f) : Color.white;
        c.bg = berserk ? new Color(0.09f, 0.03f, 0.03f, 0.90f) : new Color(0.03f, 0.06f, 0.10f, 0.90f);

        if (casting)
        {
            c.accent = Color.Lerp(main, Color.white, fast * 0.5f);
            c.glow = 1f;
            c.status = "CASTING";
            c.statusColor = Color.white;
        }
        else if (ready)
        {
            c.accent = main;
            c.glow = 0.35f + 0.35f * slow;
            c.status = "READY";
            c.statusColor = Color.Lerp(main, Color.white, 0.35f);
        }
        else
        {
            c.accent = Color.Lerp(main * 0.55f, main, cd);
            c.glow = 0f;
            c.status = sp.CooldownRemaining.ToString("0.0") + "s";
            c.statusColor = new Color(0.8f, 0.82f, 0.88f);
        }

        Rect bar = Card(x, y, w, h, c);

        Color a = berserk ? new Color(0.8f, 0.07f, 0.05f) : new Color(0.08f, 0.40f, 0.85f);
        Color b = berserk ? new Color(1f, 0.65f, 0.2f) : new Color(0.55f, 0.95f, 1f);
        Bar(bar, casting ? 1f : cd, a, b, ready ? 1.0f : 0.5f, ready ? 0.55f : 0.25f);
    }

    // ---------- installs itself in every level ----------
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (Object.FindFirstObjectByType<PlayerSkillHud>() != null)
            return;

        GameObject go = new GameObject("PlayerSkillHud");
        Object.DontDestroyOnLoad(go);
        go.AddComponent<PlayerSkillHud>();
    }
}
