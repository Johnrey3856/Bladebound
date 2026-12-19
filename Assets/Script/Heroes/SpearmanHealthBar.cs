using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The Spearman's own health bar (from "Spearman Health Bar Sprite Sheet").
/// Built at runtime on its own overlay canvas; the Warrior bar is hidden while it is shown.
/// The bar colour follows the health: cyan > yellow > orange > red.
/// </summary>
public class SpearmanHealthBar : MonoBehaviour
{
    public Sprite frame;
    public Sprite fillCyan, fillYellow, fillOrange, fillRed;

    // fill area inside the 700 px wide frame image
    private const float ImgW = 700f, FillStart = 171f, FillEnd = 591f;

    private PlayerHealth health;
    private GameObject root;
    private Image frameImg, trailImg, fillImg;
    private RectTransform rootRt;
    private float shown = 1f, trail = 1f, lastPct = 1f, flash;
    private Vector2 basePos;

    public void Init(Sprite frameSprite, Sprite cyan, Sprite yellow, Sprite orange, Sprite red)
    {
        frame = frameSprite; fillCyan = cyan; fillYellow = yellow; fillOrange = orange; fillRed = red;
    }

    private void Start()
    {
        health = GetComponent<PlayerHealth>();
        if (health == null || frame == null) { enabled = false; return; }

        HideWarriorBar();
        Build();
        shown = trail = lastPct = Pct();
    }

    private float Pct()
    {
        return health.maxHealth <= 0 ? 0f : Mathf.Clamp01((float)health.CurrentHealth / health.maxHealth);
    }

    // The Warrior bar (slider + portrait) lives on the scene canvas; the Spearman does not use it.
    private void HideWarriorBar()
    {
        HealthBarScript hbs = GetComponent<HealthBarScript>();
        if (hbs == null || hbs.healthBarSlider == null) return;

        hbs.healthBarSlider.gameObject.SetActive(false);

        Canvas cv = hbs.healthBarSlider.GetComponentInParent<Canvas>();
        if (cv == null) return;
        Canvas top = cv.rootCanvas;
        foreach (Transform child in top.transform)
        {
            RectTransform rt = child as RectTransform;
            Image im = child.GetComponent<Image>();
            if (rt == null || im == null) continue;
            if (child.name == "DeathScreen") continue;
            // the round portrait that sits at the top-left corner next to the bar
            if (rt.anchoredPosition.x < -400f && rt.anchoredPosition.y > 300f && child.childCount == 0)
                child.gameObject.SetActive(false);
        }
    }

    private void Build()
    {
        root = new GameObject("Spearman Health Bar");
        Canvas c = root.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 5;
        CanvasScaler cs = root.AddComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920f, 1080f);
        cs.matchWidthOrHeight = 0.5f;

        GameObject holder = new GameObject("Bar");
        holder.transform.SetParent(root.transform, false);
        rootRt = holder.AddComponent<RectTransform>();
        rootRt.anchorMin = rootRt.anchorMax = new Vector2(0f, 1f);
        rootRt.pivot = new Vector2(0f, 1f);
        // same place and size as the Warrior's bar (portrait centre ~ (125, 82), bar end ~ x 570 at 1920x1080)
        float scale = 0.767f;
        rootRt.sizeDelta = new Vector2(ImgW * scale, 200f * scale);
        basePos = new Vector2(48f, -5f);
        rootRt.anchoredPosition = basePos;

        frameImg = Layer(holder.transform, "Frame", frame, false);
        trailImg = Layer(holder.transform, "Trail", fillCyan, true);
        fillImg = Layer(holder.transform, "Fill", fillCyan, true);
        trailImg.color = new Color(1f, 1f, 1f, 0.55f);
    }

    private static Image Layer(Transform parent, string name, Sprite s, bool filled)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        Image im = go.AddComponent<Image>();
        im.sprite = s;
        im.raycastTarget = false;
        if (filled)
        {
            im.type = Image.Type.Filled;
            im.fillMethod = Image.FillMethod.Horizontal;
            im.fillOrigin = (int)Image.OriginHorizontal.Left;
        }
        return im;
    }

    private static float Amount(float pct)
    {
        return (FillStart + pct * (FillEnd - FillStart)) / ImgW;
    }

    private void Update()
    {
        if (root == null) return;

        bool dead = health.IsDead();
        root.SetActive(!dead);
        if (dead) return;

        // like the Warrior bar: plain red fill that follows the health directly
        float pct = Pct();
        if (fillImg.sprite != fillRed && fillRed != null) fillImg.sprite = fillRed;
        trailImg.enabled = false;
        fillImg.fillAmount = Amount(pct);
        fillImg.color = Color.white;
        frameImg.color = Color.white;
        rootRt.anchoredPosition = basePos;
    }

    private void OnDestroy()
    {
        if (root != null) Destroy(root);
    }
}
