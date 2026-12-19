using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Makes the hero select screen look great: a glowing stage with floating embers behind the hero,
// an info panel (name, role, description, stat bars) on the left, the skill list on the right,
// big hero cards at the bottom and slide / flash animations when you switch hero.
// Everything is built by code on top of HeroSelectMenu, so it follows the selected hero automatically.
[RequireComponent(typeof(HeroSelectMenu))]
public class HeroSelectFx : MonoBehaviour
{
    private class Skill { public string key, name, desc; public Skill(string k, string n, string d) { key = k; name = n; desc = d; } }

    private class Row
    {
        public RectTransform rt; public CanvasGroup cg;
        public Image badge, badgeBorder; public TextMeshProUGUI key, name, desc;
    }

    private class Ember { public RectTransform rt; public Image img; public float speed, sway, phase, size, x; }

    private HeroSelectMenu menu;
    private RectTransform root;
    private TMP_FontAsset headFont;
    private Sprite glowSprite, whiteSprite;
    private bool built;

    private Image glowBig, glowStage, beam;
    private readonly List<Ember> embers = new List<Ember>();
    private RectTransform leftBox, rightBox;
    private CanvasGroup leftGroup, rightGroup;
    private Image leftBorder, rightBorder, leftLine, rightLine;
    private TextMeshProUGUI roleText, skillsTitle, statsTitle;
    private readonly TextMeshProUGUI[] statLabel = new TextMeshProUGUI[3];
    private readonly TextMeshProUGUI[] statValue = new TextMeshProUGUI[3];
    private readonly Image[,] statSeg = new Image[3, 5];
    private readonly Row[] rows = new Row[6];
    private readonly List<Image> cardGlows = new List<Image>();
    private readonly List<TextMeshProUGUI> cardNames = new List<TextMeshProUGUI>();
    private RectTransform arrowL, arrowR;

    private int shown = -1;
    private float switchT = 1f, clock;
    private Color accent = new Color(1f, 0.35f, 0.2f);
    private Color accentNow = new Color(1f, 0.35f, 0.2f);

    private static readonly string[] StatNames = { "REACH", "DAMAGE", "SPEED" };

    // ------------------------------------------------------------------ data
    private static Color AccentOf(string id)
    {
        if (id == "Spearman") return new Color(0.30f, 0.70f, 1f);
        return new Color(1f, 0.38f, 0.18f);
    }

    private static string RoleOf(string id)
    {
        if (id == "Spearman") return "NEON LANCER";
        return "BALANCED SWORDSMAN";
    }

    private static Skill[] SkillsOf(string id)
    {
        if (id == "Spearman")
            return new Skill[]
            {
                new Skill("Q", "GUARD", "Raise your shield and block hits"),
                new Skill("E", "CRESCENT SLASH", "Sends a wave of light forward"),
                new Skill("R", "SPEAR DASH", "A piercing charge through foes"),
                new Skill("F", "WHIRLWIND", "Spin the spear around you"),
                new Skill("C", "SPEAR SLAM", "Smash the ground, shock enemies"),
                new Skill("V", "PHANTOM RUSH", "A flurry of rapid strikes")
            };
        return new Skill[]
        {
            new Skill("Q", "GUARD", "Raise your shield and block hits"),
            new Skill("E", "TORNADO STRIKE", "A spinning storm of blades"),
            new Skill("R", "BERSERKER MODE", "Unleash rage after enough kills")
        };
    }

    private static int Level(string word)
    {
        word = word.Trim().ToLowerInvariant();
        if (word.Contains("very")) return 5;
        if (word.Contains("short") || word.Contains("low") || word.Contains("slow") || word.Contains("tight")) return 2;
        if (word.Contains("medium") || word.Contains("normal") || word.Contains("average")) return 3;
        if (word.Contains("high") || word.Contains("long") || word.Contains("fast")) return 4;
        return 3;
    }

    // "Reach: Medium   |   Damage: High   |   Speed: Normal"  ->  words
    private static string[] ParseStats(string s)
    {
        string[] r = { "Medium", "Medium", "Normal" };
        if (string.IsNullOrEmpty(s)) return r;
        string[] parts = s.Split('|');
        for (int i = 0; i < parts.Length && i < 3; i++)
        {
            int c = parts[i].IndexOf(':');
            if (c >= 0) r[i] = parts[i].Substring(c + 1).Trim();
        }
        return r;
    }

    // ------------------------------------------------------------------ helpers
    private static Sprite MakeGlow()
    {
        const int N = 128;
        Texture2D t = new Texture2D(N, N, TextureFormat.RGBA32, false);
        t.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(N * 0.5f, N * 0.5f)) / (N * 0.5f);
                float a = Mathf.Clamp01(1f - d);
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a * a * (3f - 2f * a)));
            }
        t.Apply();
        t.hideFlags = HideFlags.HideAndDontSave;
        return Sprite.Create(t, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite MakeWhite()
    {
        Texture2D t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        t.SetPixels(new Color[] { Color.white, Color.white, Color.white, Color.white });
        t.Apply();
        t.hideFlags = HideFlags.HideAndDontSave;
        return Sprite.Create(t, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 100f);
    }

    private RectTransform NewRect(string name, Transform parent, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    private Image NewImage(string name, Transform parent, Vector2 pos, Vector2 size, Color c, Sprite sp)
    {
        RectTransform rt = NewRect(name, parent, pos, size);
        Image im = rt.gameObject.AddComponent<Image>();
        im.sprite = sp != null ? sp : whiteSprite;
        im.color = c;
        im.raycastTarget = false;
        return im;
    }

    private TextMeshProUGUI NewText(string name, Transform parent, Vector2 pos, Vector2 size, string text, float fontSize, TextAlignmentOptions align, Color c, bool head)
    {
        RectTransform rt = NewRect(name, parent, pos, size);
        TextMeshProUGUI t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (head && headFont != null) t.font = headFont;
        else if (menu.nameText != null) t.font = menu.nameText.font;
        t.text = text;
        t.fontSize = fontSize;
        t.alignment = align;
        t.color = c;
        t.enableWordWrapping = false;
        t.raycastTarget = false;
        return t;
    }

    private void StyleExisting(TextMeshProUGUI t, Transform parent, Vector2 pos, Vector2 size, float fontSize, TextAlignmentOptions align, bool head, bool wrap)
    {
        if (t == null) return;
        RectTransform rt = t.rectTransform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        if (head && headFont != null) t.font = headFont;
        t.fontSize = fontSize;
        t.alignment = align;
        t.enableWordWrapping = wrap;
        t.overflowMode = TextOverflowModes.Overflow;
    }

    // ------------------------------------------------------------------ build
    private void OnEnable()
    {
        if (menu == null) menu = GetComponent<HeroSelectMenu>();
        if (root == null) root = (RectTransform)transform;
        if (!built) Build();
        shown = -1;
        switchT = 0f;
        clock = 0f;
    }

private void Build()
    {
        built = true;
        glowSprite = MakeGlow();
        whiteSprite = MakeWhite();
        headFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/Oswald Bold SDF");

        // ---- stage glow behind the hero ----
        glowBig = NewImage("FX Glow", root, new Vector2(0f, 70f), new Vector2(1100f, 1100f), new Color(1f, 0.4f, 0.2f, 0.35f), glowSprite);
        glowStage = NewImage("FX Stage Glow", root, new Vector2(0f, -150f), new Vector2(980f, 300f), new Color(1f, 0.4f, 0.2f, 0.45f), glowSprite);
        beam = NewImage("FX Beam", root, new Vector2(0f, 80f), new Vector2(380f, 1200f), new Color(1f, 0.5f, 0.3f, 0.10f), glowSprite);
        glowBig.transform.SetSiblingIndex(1);
        beam.transform.SetSiblingIndex(2);
        glowStage.transform.SetSiblingIndex(3);

        // ---- floating embers ----
        for (int i = 0; i < 42; i++)
        {
            Ember e = new Ember();
            e.size = Random.Range(10f, 30f);
            Image im = NewImage("FX Ember", root, Vector2.zero, new Vector2(e.size, e.size), Color.white, glowSprite);
            im.transform.SetSiblingIndex(4);
            e.img = im; e.rt = im.rectTransform;
            e.speed = Random.Range(26f, 95f);
            e.sway = Random.Range(10f, 45f);
            e.phase = Random.Range(0f, 100f);
            e.x = Random.Range(-940f, 940f);
            e.rt.anchoredPosition = new Vector2(e.x, Random.Range(-560f, 560f));
            embers.Add(e);
        }

        Color panelBack = new Color(0.015f, 0.015f, 0.04f, 0.93f);

        // ---- left info panel ----
        leftBox = NewRect("FX Info Panel", root, new Vector2(-690f, 35f), new Vector2(480f, 640f));
        leftGroup = leftBox.gameObject.AddComponent<CanvasGroup>();
        leftBorder = NewImage("Border", leftBox, Vector2.zero, new Vector2(486f, 646f), accent, null);
        NewImage("Back", leftBox, Vector2.zero, new Vector2(480f, 640f), panelBack, null);

        roleText = NewText("Role", leftBox, new Vector2(0f, 282f), new Vector2(440f, 36f), "", 26f, TextAlignmentOptions.Left, accent, true);
        roleText.characterSpacing = 6f;
        StyleExisting(menu.nameText, leftBox, new Vector2(0f, 214f), new Vector2(440f, 96f), 78f, TextAlignmentOptions.Left, true, false);
        menu.nameText.fontStyle = FontStyles.Normal;
        menu.nameText.characterSpacing = 3f;
        menu.nameText.color = Color.white;
        menu.nameText.enableVertexGradient = true;
        leftLine = NewImage("Line", leftBox, new Vector2(0f, 155f), new Vector2(430f, 4f), accent, null);
        StyleExisting(menu.descText, leftBox, new Vector2(0f, 92f), new Vector2(430f, 110f), 29f, TextAlignmentOptions.TopLeft, false, true);
        menu.descText.color = new Color(0.86f, 0.88f, 0.94f, 1f);
        menu.descText.fontStyle = FontStyles.Normal;

        statsTitle = NewText("StatsTitle", leftBox, new Vector2(0f, 8f), new Vector2(430f, 34f), "STATS", 24f, TextAlignmentOptions.Left, new Color(1f, 1f, 1f, 0.55f), true);
        statsTitle.characterSpacing = 8f;
        for (int s = 0; s < 3; s++)
        {
            float y = -55f - s * 78f;
            NewImage("RowBack", leftBox, new Vector2(0f, y), new Vector2(440f, 64f), new Color(1f, 1f, 1f, 0.05f), null);
            statLabel[s] = NewText("StatLabel", leftBox, new Vector2(-135f, y), new Vector2(150f, 40f), StatNames[s], 28f, TextAlignmentOptions.Left, Color.white, true);
            statLabel[s].characterSpacing = 3f;
            for (int k = 0; k < 5; k++)
                statSeg[s, k] = NewImage("Seg", leftBox, new Vector2(-45f + k * 38f, y), new Vector2(32f, 24f), new Color(1f, 1f, 1f, 0.12f), null);
            statValue[s] = NewText("StatValue", leftBox, new Vector2(165f, y), new Vector2(100f, 40f), "", 22f, TextAlignmentOptions.Right, accent, true);
        }

        // ---- right skills panel ----
        rightBox = NewRect("FX Skills Panel", root, new Vector2(690f, 35f), new Vector2(480f, 640f));
        rightGroup = rightBox.gameObject.AddComponent<CanvasGroup>();
        rightBorder = NewImage("Border", rightBox, Vector2.zero, new Vector2(486f, 646f), accent, null);
        NewImage("Back", rightBox, Vector2.zero, new Vector2(480f, 640f), panelBack, null);
        skillsTitle = NewText("SkillsTitle", rightBox, new Vector2(0f, 282f), new Vector2(440f, 40f), "SKILLS", 34f, TextAlignmentOptions.Left, Color.white, true);
        skillsTitle.characterSpacing = 8f;
        rightLine = NewImage("Line", rightBox, new Vector2(0f, 245f), new Vector2(430f, 4f), accent, null);
        TextMeshProUGUI hint = NewText("Hint", rightBox, new Vector2(0f, -285f), new Vector2(430f, 30f), "PRESS THE KEY IN GAME TO CAST", 18f, TextAlignmentOptions.Center, new Color(1f, 1f, 1f, 0.35f), true);
        hint.characterSpacing = 4f;
        hint.gameObject.SetActive(false);   // no room for it when a hero has six skills

        for (int i = 0; i < rows.Length; i++)
        {
            Row r = new Row();
            float y = 178f - i * 86f;
            r.rt = NewRect("Skill Row", rightBox, new Vector2(0f, y), new Vector2(450f, 76f));
            r.cg = r.rt.gameObject.AddComponent<CanvasGroup>();
            NewImage("RowBack", r.rt, Vector2.zero, new Vector2(450f, 74f), new Color(1f, 1f, 1f, 0.05f), null);
            r.badgeBorder = NewImage("BadgeBorder", r.rt, new Vector2(-185f, 0f), new Vector2(62f, 62f), accent, null);
            r.badge = NewImage("Badge", r.rt, new Vector2(-185f, 0f), new Vector2(56f, 56f), new Color(0.04f, 0.05f, 0.09f, 1f), null);
            r.key = NewText("Key", r.rt, new Vector2(-185f, 0f), new Vector2(56f, 56f), "", 36f, TextAlignmentOptions.Center, Color.white, true);
            r.name = NewText("Name", r.rt, new Vector2(30f, 15f), new Vector2(330f, 36f), "", 30f, TextAlignmentOptions.Left, Color.white, true);
            r.name.characterSpacing = 2f;
            r.desc = NewText("Desc", r.rt, new Vector2(30f, -17f), new Vector2(330f, 30f), "", 20f, TextAlignmentOptions.Left, new Color(0.72f, 0.76f, 0.86f, 1f), false);
            rows[i] = r;
        }

        // ---- arrows next to the hero ----
        Transform al = root.Find("ArrowLeft"), ar = root.Find("ArrowRight");
        if (al != null) { arrowL = (RectTransform)al; arrowL.anchoredPosition = new Vector2(-345f, -40f); arrowL.SetAsLastSibling(); }
        if (ar != null) { arrowR = (RectTransform)ar; arrowR.anchoredPosition = new Vector2(345f, -40f); arrowR.SetAsLastSibling(); }

        // ---- the hero cards at the bottom ----
        if (menu.statsText != null) menu.statsText.gameObject.SetActive(false);
        int n = 0;
        for (int i = 0; menu.slotFrames != null && i < menu.slotFrames.Length; i++) if (menu.slotFrames[i] != null) n++;
        int idx = 0;
        for (int i = 0; menu.slotFrames != null && i < menu.slotFrames.Length; i++)
        {
            Image slot = menu.slotFrames[i];
            if (slot == null) continue;
            RectTransform sr = slot.rectTransform;
            float x = (idx - (n - 1) * 0.5f) * 190f;
            sr.anchoredPosition = new Vector2(x, -402f);
            sr.sizeDelta = new Vector2(150f, 150f);

            Image g = NewImage("FX Card Glow", root, new Vector2(x, -402f), new Vector2(330f, 330f), accent, glowSprite);
            g.transform.SetSiblingIndex(slot.transform.GetSiblingIndex());
            cardGlows.Add(g);

            string title = i < menu.heroes.Length ? menu.heroes[i].title.ToUpperInvariant() : "";
            TextMeshProUGUI nm = NewText("FX Card Name", root, new Vector2(x, -516f), new Vector2(220f, 34f), title, 26f, TextAlignmentOptions.Center, Color.white, true);
            nm.characterSpacing = 4f;
            cardNames.Add(nm);
            idx++;
        }
    }

    // ------------------------------------------------------------------ update
    private void Update()
    {
        if (!built || menu == null) return;
        clock += Time.unscaledDeltaTime;

        int cur = menu.Index;
        if (cur != shown) { shown = cur; switchT = 0f; Refresh(); }
        switchT = Mathf.Min(1f, switchT + Time.unscaledDeltaTime / 0.45f);
        float ease = 1f - Mathf.Pow(1f - switchT, 3f);

        accentNow = Color.Lerp(accentNow, accent, 1f - Mathf.Exp(-9f * Time.unscaledDeltaTime));
        Color a = accentNow;
        float pulse = 0.5f + 0.5f * Mathf.Sin(clock * 2.2f);

        // glow behind the hero: pulses, and flashes bigger when you switch
        float flash = 1f - ease;
        glowBig.color = new Color(a.r, a.g, a.b, 0.30f + 0.10f * pulse + 0.45f * flash);
        glowBig.rectTransform.localScale = Vector3.one * (1f + 0.04f * pulse + 0.35f * flash);
        glowStage.color = new Color(a.r, a.g, a.b, 0.38f + 0.18f * pulse + 0.35f * flash);
        beam.color = new Color(a.r, a.g, a.b, 0.07f + 0.05f * Mathf.Sin(clock * 1.3f) + 0.25f * flash);
        beam.rectTransform.localScale = new Vector3(1f + 0.15f * pulse + flash, 1f, 1f);

        // embers drift upward in the hero colour
        for (int i = 0; i < embers.Count; i++)
        {
            Ember e = embers[i];
            Vector2 p = e.rt.anchoredPosition;
            p.y += e.speed * Time.unscaledDeltaTime;
            p.x = e.x + Mathf.Sin(clock * 0.8f + e.phase) * e.sway;
            if (p.y > 580f) { p.y = -580f; e.x = Random.Range(-940f, 940f); }
            e.rt.anchoredPosition = p;
            float life = Mathf.InverseLerp(-580f, 580f, p.y);
            float fade = Mathf.Sin(life * Mathf.PI);
            float tw = 0.6f + 0.4f * Mathf.Sin(clock * 3f + e.phase * 3f);
            Color c = Color.Lerp(a, Color.white, 0.35f);
            e.img.color = new Color(c.r, c.g, c.b, 0.55f * fade * tw);
        }

        // panels: border / lines follow the accent, content slides in
        leftBorder.color = new Color(a.r, a.g, a.b, 0.75f + 0.2f * pulse);
        rightBorder.color = leftBorder.color;
        leftLine.color = a; rightLine.color = a;
        roleText.color = a;
        leftGroup.alpha = ease;
        rightGroup.alpha = ease;
        leftBox.anchoredPosition = new Vector2(-690f - (1f - ease) * 60f, 35f);
        rightBox.anchoredPosition = new Vector2(690f + (1f - ease) * 60f, 35f);

        for (int i = 0; i < rows.Length; i++)
        {
            Row r = rows[i];
            float delay = i * 0.07f;
            float k = Mathf.Clamp01((switchT * 0.45f - delay) / 0.2f);
            r.rt.localScale = new Vector3(1f, 1f, 1f);
            r.rt.anchoredPosition = new Vector2((1f - k) * 50f, r.rt.anchoredPosition.y);
            r.cg.alpha = k;
            r.badgeBorder.color = a;
            r.key.color = Color.Lerp(a, Color.white, 0.55f);
        }

        for (int s = 0; s < 3; s++)
            for (int k = 0; k < 5; k++)
            {
                Image seg = statSeg[s, k];
                bool on = k < levels[s];
                float grow = Mathf.Clamp01((switchT * 0.7f * 5f - k) );
                seg.color = on ? new Color(a.r, a.g, a.b, grow) : new Color(1f, 1f, 1f, 0.12f);
            }
        for (int s = 0; s < 3; s++) statValue[s].color = a;

        // name colour gradient
        Color top = Color.white, bottom = Color.Lerp(a, Color.white, 0.4f);
        menu.nameText.colorGradient = new VertexGradient(top, top, bottom, bottom);

        // hero cards
        for (int i = 0; i < cardGlows.Count; i++)
        {
            bool sel = IndexOfCard(i) == cur;
            Color g = cardGlows[i].color;
            float target = sel ? 0.55f + 0.2f * pulse : 0f;
            g = new Color(a.r, a.g, a.b, Mathf.Lerp(g.a, target, 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime)));
            cardGlows[i].color = g;
            cardNames[i].color = sel ? Color.Lerp(Color.white, a, 0.25f) : new Color(1f, 1f, 1f, 0.5f);
        }

        // arrows bob toward their side
        if (arrowL != null) arrowL.anchoredPosition = new Vector2(-345f - 10f * (0.5f + 0.5f * Mathf.Sin(clock * 3.2f)), -40f);
        if (arrowR != null) arrowR.anchoredPosition = new Vector2(345f + 10f * (0.5f + 0.5f * Mathf.Sin(clock * 3.2f)), -40f);
    }

    private readonly int[] levels = { 3, 3, 3 };

    private int IndexOfCard(int cardNo)
    {
        int c = 0;
        for (int i = 0; menu.slotFrames != null && i < menu.slotFrames.Length; i++)
        {
            if (menu.slotFrames[i] == null) continue;
            if (c == cardNo) return i;
            c++;
        }
        return -1;
    }

    private void Refresh()
    {
        if (menu.heroes == null || shown < 0 || shown >= menu.heroes.Length) return;
        HeroSelectMenu.Hero h = menu.heroes[shown];
        accent = AccentOf(h.id);
        roleText.text = RoleOf(h.id);

        string[] words = ParseStats(h.stats);
        for (int s = 0; s < 3; s++)
        {
            levels[s] = Level(words[s]);
            statValue[s].text = words[s].ToUpperInvariant();
        }

        Skill[] sk = SkillsOf(h.id);
        for (int i = 0; i < rows.Length; i++)
        {
            bool on = i < sk.Length;
            rows[i].rt.gameObject.SetActive(on);
            if (!on) continue;
            rows[i].key.text = sk[i].key;
            rows[i].name.text = sk[i].name;
            rows[i].desc.text = sk[i].desc;
        }
    }
}
