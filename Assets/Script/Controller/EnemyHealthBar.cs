using UnityEngine;

// =============================================================
// ENEMY HEALTH BAR  (every enemy in the game)
//
// - Builds itself from plain sprites (no Canvas needed)
// - Floats above the enemy and follows it
// - Shrinks and turns green -> red as the enemy loses health
// - Flashes the enemy red briefly every time it takes damage
// - Hides itself when the enemy dies
//
// Just add this component to the enemy. Nothing else to set up.
// =============================================================

public class EnemyHealthBar : MonoBehaviour
{
    [Header("Bar Size")]
    [Tooltip("Match the bar width to the enemy's body automatically.")]
    public bool autoWidth = true;

    public float barWidth = 2.5f;
    public float barHeight = 0.25f;
    public float heightAboveEnemy = 0.35f;

    [Header("Colors")]
    public Color borderColor = new Color(0f, 0f, 0f, 1f);
    public Color backgroundColor = new Color(0.15f, 0.15f, 0.15f, 0.95f);
    public Color fullColor = new Color(0.774f, 0f, 0f, 1f);   // red (same red as the other enemy bars)
    public Color lowColor = new Color(0.774f, 0f, 0f, 1f);    // red

    [Header("Hit Flash")]
    public bool flashOnHit = true;
    public Color flashColor = new Color(1f, 0.25f, 0.25f, 1f);
    public float flashDuration = 0.1f;

    [Header("Sorting")]
    public int sortingOrder = 500;

    // ---- enemy types we can read health from ----
    private FrostWolfAI wolf;
    private FrostWitchAI witch;
    private FrostFangAI fang;
    private IgnivarAI ignivar;
    private SkyEnemyAI sky;
    private GraveEnemyAI grave;
    private SlimeHealth slime;
    private SkeletonHealth skeleton;
    private GhostHealth ghost;
    private SpiderHealth spider;
    private GoblinHealth goblin;
    private SandWraithAI wraith;
    private ScarabBruteAI brute;
    private ToxicToadAI toad;
    private VineStranglerAI strangler;
    private MushroomEnemyAI mushroom;
    private CyberEnemyAI cyber;
    private CyberOverlordAI overlord;

    // ---- bar pieces ----
    private Transform barRoot;
    private Transform fillTransform;
    private SpriteRenderer fillRenderer;
    private Transform backgroundTransform;
    private Transform borderTransform;

    // ---- cached enemy data ----
    private Collider2D[] colliders;
    private SpriteRenderer[] bodySprites;
    private Color[] bodyColors;

    private float lastHealth = -1f;
    private float flashTimer;
    private bool flashing;

    private static Sprite whiteSprite;

    // =========================================================
    // SETUP
    // =========================================================

    private void Awake()
    {
        wolf = GetComponent<FrostWolfAI>();
        witch = GetComponent<FrostWitchAI>();
        fang = GetComponent<FrostFangAI>();
        ignivar = GetComponent<IgnivarAI>();
        sky = GetComponent<SkyEnemyAI>();
        grave = GetComponent<GraveEnemyAI>();
        slime = GetComponent<SlimeHealth>();
        skeleton = GetComponent<SkeletonHealth>();
        ghost = GetComponent<GhostHealth>();
        spider = GetComponent<SpiderHealth>();
        goblin = GetComponent<GoblinHealth>();
        wraith = GetComponent<SandWraithAI>();
        brute = GetComponent<ScarabBruteAI>();
        toad = GetComponent<ToxicToadAI>();
        strangler = GetComponent<VineStranglerAI>();
        mushroom = GetComponent<MushroomEnemyAI>();
        cyber = GetComponent<CyberEnemyAI>();
        overlord = GetComponent<CyberOverlordAI>();
    }

    private void Start()
    {
        if (wolf == null && witch == null && fang == null && ignivar == null && sky == null && grave == null &&
            slime == null && skeleton == null && ghost == null &&
            spider == null && goblin == null && wraith == null && brute == null && toad == null && strangler == null && mushroom == null && cyber == null && overlord == null)
        {
            Debug.LogWarning(
                "EnemyHealthBar on '" + name +
                "' found no Frost enemy script (Wolf / Witch / Fang)."
            );

            enabled = false;
            return;
        }

        // Older enemies already flash red on their own health script.
        if (wolf == null && witch == null && fang == null && ignivar == null && sky == null && grave == null)
            flashOnHit = false;

        colliders = GetComponentsInChildren<Collider2D>(true);

        bodySprites = GetComponentsInChildren<SpriteRenderer>(true);
        bodyColors = new Color[bodySprites.Length];

        for (int i = 0; i < bodySprites.Length; i++)
            bodyColors[i] = bodySprites[i].color;

        if (autoWidth)
        {
            bool found;
            Bounds body = GetBodyBounds(out found);

            if (found)
                barWidth = Mathf.Clamp(body.size.x, 1.2f, 4.5f);
        }

        BuildBar();
    }

    private static Sprite GetWhiteSprite()
    {
        if (whiteSprite == null)
        {
            Texture2D tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();

            // Pivot on the LEFT so scaling X shrinks the bar from the right.
            whiteSprite = Sprite.Create(
                tex,
                new Rect(0, 0, 1, 1),
                new Vector2(0f, 0.5f),
                1f
            );
        }

        return whiteSprite;
    }

    private SpriteRenderer MakePiece(
        string pieceName,
        Color color,
        int order,
        out Transform pieceTransform)
    {
        GameObject go = new GameObject(pieceName);
        go.transform.SetParent(barRoot, false);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = GetWhiteSprite();
        sr.color = color;
        sr.sortingOrder = order;

        pieceTransform = go.transform;

        return sr;
    }

    private void BuildBar()
    {
        // The bar is NOT a child of the enemy, because enemies flip and
        // scale themselves (negative scale) and that would distort the bar.
        GameObject root = new GameObject("HealthBar_" + name);
        barRoot = root.transform;

        float border = 0.04f;

        MakePiece("Border", borderColor, sortingOrder, out borderTransform);
        MakePiece("Background", backgroundColor, sortingOrder + 1, out backgroundTransform);
        fillRenderer = MakePiece("Fill", fullColor, sortingOrder + 2, out fillTransform);

        borderTransform.localPosition = new Vector3(-barWidth / 2f - border, 0f, 0f);
        borderTransform.localScale = new Vector3(barWidth + border * 2f, barHeight + border * 2f, 1f);

        backgroundTransform.localPosition = new Vector3(-barWidth / 2f, 0f, 0f);
        backgroundTransform.localScale = new Vector3(barWidth, barHeight, 1f);

        fillTransform.localPosition = new Vector3(-barWidth / 2f, 0f, 0f);
        fillTransform.localScale = new Vector3(barWidth, barHeight, 1f);
    }

    // =========================================================
    // READ HEALTH
    // =========================================================

    private bool TryGetHealth(out float current, out float max)
    {
        current = 0f;
        max = 0f;

        if (wolf != null)
        {
            current = wolf.GetCurrentHealth();
            max = wolf.GetMaxHealth();
        }
        else if (witch != null)
        {
            current = witch.GetCurrentHealth();
            max = witch.GetMaxHealth();
        }
        else if (fang != null)
        {
            current = fang.GetCurrentHealth();
            max = fang.GetMaxHealth();
        }
        else if (ignivar != null)
        {
            current = ignivar.GetCurrentHealth();
            max = ignivar.GetMaxHealth();
        }
        else if (grave != null)
        {
            current = grave.GetCurrentHealth();
            max = grave.GetMaxHealth();
        }
        else if (sky != null)
        {
            current = sky.GetCurrentHealth();
            max = sky.GetMaxHealth();
        }
        else if (slime != null)
        {
            current = slime.CurrentHealth;
            max = slime.maxHealth;
        }
        else if (skeleton != null)
        {
            current = skeleton.CurrentHealth;
            max = skeleton.maxHealth;
        }
        else if (ghost != null)
        {
            current = ghost.CurrentHealth;
            max = ghost.maxHealth;
        }
        else if (spider != null)
        {
            current = spider.CurrentHealth;
            max = spider.MaxHealth;
        }
        else if (goblin != null)
        {
            current = goblin.CurrentHealth;
            max = goblin.MaxHealth;
        }
        else if (wraith != null)
        {
            current = wraith.GetCurrentHealth();
            max = wraith.GetMaxHealth();
        }
        else if (brute != null)
        {
            current = brute.GetCurrentHealth();
            max = brute.GetMaxHealth();
        }
        else if (toad != null)
        {
            current = toad.GetCurrentHealth();
            max = toad.GetMaxHealth();
        }
        else if (cyber != null)
        {
            current = cyber.GetCurrentHealth();
            max = cyber.GetMaxHealth();
        }
        else if (overlord != null)
        {
            current = overlord.GetCurrentHealth();
            max = overlord.GetMaxHealth();
        }
        else if (mushroom != null)
        {
            current = mushroom.GetCurrentHealth();
            max = mushroom.GetMaxHealth();
        }
        else if (strangler != null)
        {
            current = strangler.GetCurrentHealth();
            max = strangler.GetMaxHealth();
        }
        else
        {
            return false;
        }

        return max > 0f;
    }

    // =========================================================
    // BODY BOUNDS (solid colliders only, so detection circles and
    // attack hitboxes don't make the bar float in the wrong place)
    // =========================================================

    private Bounds GetBodyBounds(out bool found)
    {
        found = false;
        Bounds combined = new Bounds(transform.position, Vector3.zero);

        if (colliders == null)
            colliders = GetComponentsInChildren<Collider2D>(true);

        foreach (Collider2D c in colliders)
        {
            if (c == null || c.isTrigger || !c.enabled)
                continue;

            if (!c.gameObject.activeInHierarchy)
                continue;

            if (!found)
            {
                combined = c.bounds;
                found = true;
            }
            else
            {
                combined.Encapsulate(c.bounds);
            }
        }

        return combined;
    }

    // =========================================================
    // UPDATE
    // =========================================================

    private void LateUpdate()
    {
        if (barRoot == null)
            return;

        float current, max;

        if (!TryGetHealth(out current, out max))
            return;

        // ---------- first frame: remember starting health ----------
        if (lastHealth < 0f)
            lastHealth = current;

        // ---------- took damage? flash the enemy ----------
        if (current < lastHealth - 0.01f && flashOnHit)
            StartFlash();

        lastHealth = current;

        UpdateFlash();

        // ---------- dead: hide the bar ----------
        if (current <= 0f)
        {
            if (barRoot.gameObject.activeSelf)
                barRoot.gameObject.SetActive(false);

            return;
        }

        if (!barRoot.gameObject.activeSelf)
            barRoot.gameObject.SetActive(true);

        // ---------- fill amount + color ----------
        float percent = Mathf.Clamp01(current / max);

        fillTransform.localScale = new Vector3(barWidth * percent, barHeight, 1f);
        fillRenderer.color = Color.Lerp(lowColor, fullColor, percent);

        // ---------- follow the enemy ----------
        bool found;
        Bounds body = GetBodyBounds(out found);

        Vector3 position;

        if (found)
            position = new Vector3(body.center.x, body.max.y + heightAboveEnemy, 0f);
        else
            position = transform.position + Vector3.up * 2f;

        barRoot.position = position;
    }

    // =========================================================
    // HIT FLASH
    // =========================================================

    private void StartFlash()
    {
        flashing = true;
        flashTimer = flashDuration;

        for (int i = 0; i < bodySprites.Length; i++)
        {
            if (bodySprites[i] != null)
                bodySprites[i].color = flashColor;
        }
    }

    private void UpdateFlash()
    {
        if (!flashing)
            return;

        flashTimer -= Time.deltaTime;

        if (flashTimer > 0f)
        {
            // keep forcing the color in case an animation changes it
            for (int i = 0; i < bodySprites.Length; i++)
            {
                if (bodySprites[i] != null)
                    bodySprites[i].color = flashColor;
            }

            return;
        }

        flashing = false;

        for (int i = 0; i < bodySprites.Length; i++)
        {
            if (bodySprites[i] != null)
                bodySprites[i].color = bodyColors[i];
        }
    }

    // =========================================================
    // CLEAN UP
    // =========================================================

    private void OnDisable()
    {
        if (barRoot != null)
            barRoot.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        if (barRoot != null)
            barRoot.gameObject.SetActive(true);
    }

    private void OnDestroy()
    {
        if (barRoot != null)
            Destroy(barRoot.gameObject);
    }
}
