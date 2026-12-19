using UnityEngine;

// =============================================================
// ARROW LAUNCHER
//
// A wall trap that shoots an arrow every few seconds. It flashes
// just before it fires, so you can learn the rhythm and jump the
// arrow (or go around it).
//
//   direction     1 = shoots to the right, -1 = to the left
//   interval      seconds between shots
//   initialDelay  seconds before the first shot (stagger launchers)
//   muzzle        where the arrow appears, relative to the launcher
// =============================================================

public class ArrowLauncher : MonoBehaviour
{
    public int direction = 1;
    public float interval = 2.6f;
    public float initialDelay = 0f;
    public float arrowSpeed = 11f;
    public float damage = 10f;
    public Vector2 muzzle = new Vector2(1.2f, 0.4f);
    public float warning = 0.4f;

    private static Sprite arrowSprite;

    private SpriteRenderer sprite;
    private Color baseColor;
    private float timer;

    private void Start()
    {
        sprite = GetComponent<SpriteRenderer>();

        if (sprite != null)
            baseColor = sprite.color;

        timer = interval + initialDelay;
    }

    private void Update()
    {
        timer -= Time.deltaTime;

        // the warning flash
        if (sprite != null)
        {
            if (timer <= warning && timer > 0f)
            {
                float flash = Mathf.PingPong(Time.time * 14f, 1f);
                sprite.color = Color.Lerp(baseColor, new Color(1f, 0.8f, 0.5f), flash);
            }
            else
            {
                sprite.color = baseColor;
            }
        }

        if (timer <= 0f)
        {
            Fire();
            timer = interval;
        }
    }

    private void Fire()
    {
        GameObject arrow = new GameObject("Temple Arrow");
        arrow.transform.position = transform.position + (Vector3)muzzle;
        arrow.transform.localScale = new Vector3(direction, 1f, 1f);

        SpriteRenderer sr = arrow.AddComponent<SpriteRenderer>();
        sr.sprite = GetArrowSprite();
        sr.sortingOrder = 2;

        BoxCollider2D box = arrow.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(1.1f, 0.25f);

        Rigidbody2D body = arrow.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;

        TempleArrow a = arrow.AddComponent<TempleArrow>();
        a.speed = arrowSpeed;
        a.damage = damage;
        a.direction = direction;
        a.owner = transform;
    }

    // a small pixel-art arrow, drawn in code
    private static Sprite GetArrowSprite()
    {
        if (arrowSprite != null)
            return arrowSprite;

        int w = 32, h = 8;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;

        Color clear = new Color(0f, 0f, 0f, 0f);
        Color shaft = new Color(0.55f, 0.85f, 1f, 1f);
        Color head = new Color(0.95f, 1f, 1f, 1f);
        Color tail = new Color(0.3f, 0.6f, 0.95f, 1f);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                Color c = clear;

                bool shaftRow = (y == 3 || y == 4);

                if (shaftRow && x >= 2 && x < w - 8)
                    c = x < 8 ? tail : shaft;

                // feathers at the back
                if (x >= 0 && x < 5 && Mathf.Abs(y - 3.5f) <= 1.5f + (x < 3 ? 1f : 0f) && x % 2 == 0)
                    c = tail;

                // the arrow head: a triangle
                float reach = (w - 1 - x) / 2.2f;

                if (x >= w - 9 && Mathf.Abs(y - 3.5f) <= reach)
                    c = head;

                tex.SetPixel(x, y, c);
            }
        }

        tex.Apply();

        arrowSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 24f);

        return arrowSprite;
    }
}
