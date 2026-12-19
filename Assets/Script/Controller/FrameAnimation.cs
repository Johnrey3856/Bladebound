using UnityEngine;

// =============================================================
// FRAME ANIMATION
//
// Plays a list of sprites one after another, like a flip-book.
// Used for effects (a flying sand bolt, a sandstorm, a dash trail)
// that are created while the game is running.
//
//   frames          the pictures, in order (a picture may repeat)
//   fps             pictures per second
//   loop            keep going forever
//   destroyAtEnd    remove the object when the last picture has shown
//   fadeOut         slowly fade to transparent over the whole animation
// =============================================================

[RequireComponent(typeof(SpriteRenderer))]
public class FrameAnimation : MonoBehaviour
{
    public Sprite[] frames;
    public float fps = 12f;
    public bool loop = true;
    public bool destroyAtEnd = false;
    public bool fadeOut = false;

    private SpriteRenderer sprite;
    private float time;
    private Color baseColor;

    private void Awake()
    {
        sprite = GetComponent<SpriteRenderer>();
        baseColor = sprite.color;

        if (frames != null && frames.Length > 0)
            sprite.sprite = frames[0];
    }

    // for effects created by code
    public void Setup(Sprite[] newFrames, float newFps, bool newLoop, bool newDestroyAtEnd, bool newFadeOut)
    {
        frames = newFrames;
        fps = newFps;
        loop = newLoop;
        destroyAtEnd = newDestroyAtEnd;
        fadeOut = newFadeOut;

        if (sprite == null)
            sprite = GetComponent<SpriteRenderer>();

        baseColor = sprite.color;

        if (frames != null && frames.Length > 0)
            sprite.sprite = frames[0];
    }

    private void Update()
    {
        if (frames == null || frames.Length == 0)
            return;

        time += Time.deltaTime;

        int index = Mathf.FloorToInt(time * fps);
        float total = frames.Length / Mathf.Max(0.01f, fps);

        if (index >= frames.Length)
        {
            if (loop)
            {
                index %= frames.Length;
            }
            else
            {
                if (destroyAtEnd)
                {
                    Destroy(gameObject);
                    return;
                }

                index = frames.Length - 1;
            }
        }

        sprite.sprite = frames[index];

        if (fadeOut)
        {
            Color c = baseColor;
            c.a = Mathf.Lerp(baseColor.a, 0f, Mathf.Clamp01(time / total));
            sprite.color = c;
        }
    }
}
