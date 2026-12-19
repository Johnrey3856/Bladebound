using UnityEngine;
using UnityEngine.InputSystem;

// =============================================================
// PLAYER GUARD  -  hold Q
//
// 1. RAISE   the warrior lifts the shield
// 2. HOLD    shield up while the key is held (the warrior stands still)
//            - hits are reduced by 80%
//            - a hit in the first moments of the guard (PERFECT GUARD) does no damage
//            - every blocked hit plays the BLOCK animation with the blue shield flash
//            - blocking drains the guard meter; when it is empty the guard BREAKS
// 3. RETURN  releasing the key lowers the shield
//
// PlayerHealth asks Absorb() before it takes a hit.
// =============================================================

public class PlayerGuard : MonoBehaviour
{
    [Header("Key")]
    public Key guardKey = Key.Q;

    [Header("Frames (Skills v2.png)")]
    public Sprite[] idle;
    public Sprite[] raise;
    public Sprite[] hold;
    public Sprite[] block;
    public Sprite[] recover;

    [Header("Berserker guard (used while berserker mode is on)")]
    public Sprite[] bRaise;
    public Sprite[] bHold;
    public Sprite[] bBlock;
    public Sprite[] bRecover;

    [Header("Timing")]
    public float raiseFrameTime = 0.04f;
    public float holdFrameTime = 0.09f;
    public float blockFrameTime = 0.04f;
    public float recoverFrameTime = 0.04f;

    [Header("Guard")]
    [Range(0f, 1f)] public float damageReduction = 0.8f;
    public float perfectWindow = 0.25f;
    public float maxGuard = 100f;
    public float drainPerDamage = 2f;
    public float regenPerSecond = 25f;
    public float breakLockTime = 1.5f;
    public float cooldownAfter = 0.3f;

    private enum Phase { None, Raise, Hold, Block, Recover }

    private Phase phase = Phase.None;
    private int frame;
    private float timer;
    private float guardTime;
    private float meter;
    private float lockTimer;
    private bool broken;

    private float savedGravity;
    private PlayerController controller;
    private PlayerHealth health;
    private PlayerSpecialAttack special;
    private SpriteRenderer spriteRenderer;
    private Animator animator;
    private Rigidbody2D rb;
    private GUIStyle textStyle;

    public bool IsGuarding { get { return phase == Phase.Hold || phase == Phase.Block || (phase == Phase.Raise && frame >= 1); } }
    public bool IsActive { get { return phase != Phase.None; } }
    public float Meter01 { get { return maxGuard <= 0f ? 1f : Mathf.Clamp01(meter / maxGuard); } }
    public bool IsBroken { get { return broken; } }

    private void Awake()
    {
        controller = GetComponent<PlayerController>();
        health = GetComponent<PlayerHealth>();
        special = GetComponent<PlayerSpecialAttack>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();
        rb = GetComponent<Rigidbody2D>();
        meter = maxGuard;
    }

    private void OnDisable()
    {
        if (IsActive)
            End(false);
    }

    private void Update()
    {
        if (lockTimer > 0f)
            lockTimer -= Time.deltaTime;

        if (IsActive)
        {
            if (health != null && health.IsDead())
            {
                End(false);
                return;
            }

            Step(Time.deltaTime);
            return;
        }

        // the meter fills back up while the shield is down
        meter = Mathf.Min(maxGuard, meter + regenPerSecond * Time.deltaTime);
        if (broken && meter >= maxGuard * 0.5f)
            broken = false;

        if (Keyboard.current != null && Keyboard.current[guardKey].isPressed)
            TryGuard();
    }

    // =========================================================
    // START
    // =========================================================

    public bool TryGuard()
    {
        if (IsActive || broken || lockTimer > 0f)
            return false;

        if (raise == null || raise.Length == 0 || hold == null || hold.Length == 0)
            return false;

        if (Time.timeScale <= 0f)
            return false;

        if (health != null && health.IsDead())
            return false;

        if (controller == null || !controller.enabled || controller.IsBusy)
            return false;

        if (special != null && special.IsCasting)
            return false;

        // on the ground only
        if (rb != null && Mathf.Abs(rb.linearVelocity.y) > 0.2f)
            return false;

        phase = Phase.Raise;
        frame = 0;
        timer = 0f;
        guardTime = 0f;

        controller.inputLocked = true;

        if (rb != null)
        {
            savedGravity = rb.gravityScale;
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        }

        if (animator != null)
            animator.enabled = false;

        Apply();
        return true;
    }

    // =========================================================
    // THE GUARD (frame by frame)
    // =========================================================

    private static Sprite[] Pick(Sprite[] berserk, Sprite[] normal)
    {
        return BerserkerMode.Active && berserk != null && berserk.Length > 0 ? berserk : normal;
    }

    private Sprite[] Frames()
    {
        switch (phase)
        {
            case Phase.Raise: return Pick(bRaise, raise);
            case Phase.Hold: return Pick(bHold, hold);
            case Phase.Block: return Pick(bBlock, block);
            case Phase.Recover: return Pick(bRecover, recover);
        }
        return null;
    }

    private float FrameTime()
    {
        switch (phase)
        {
            case Phase.Raise: return Mathf.Max(0.01f, raiseFrameTime);
            case Phase.Hold: return Mathf.Max(0.01f, holdFrameTime);
            case Phase.Block: return Mathf.Max(0.01f, blockFrameTime);
            case Phase.Recover: return Mathf.Max(0.01f, recoverFrameTime);
        }
        return 0.05f;
    }

    private void Step(float dt)
    {
        // the warrior stands still while guarding
        if (rb != null)
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);

        if (phase == Phase.Hold || phase == Phase.Block)
            guardTime += dt;

        bool held = Keyboard.current != null && Keyboard.current[guardKey].isPressed;

        // letting go (or a broken guard) lowers the shield at once
        if ((phase == Phase.Hold || phase == Phase.Block) && (!held || broken))
        {
            SetPhase(Phase.Recover);
            return;
        }

        timer += dt;

        while (timer >= FrameTime())
        {
            timer -= FrameTime();
            frame++;

            Sprite[] f = Frames();

            if (f == null || frame >= f.Length)
            {
                if (!NextPhase(held))
                    return;
            }

            Apply();
        }
    }

    private bool NextPhase(bool held)
    {
        switch (phase)
        {
            case Phase.Raise:
                if (held) SetPhase(Phase.Hold);
                else SetPhase(Phase.Recover);
                return true;

            case Phase.Hold:
                frame = 0;                     // loop the held pose
                return true;

            case Phase.Block:
                if (held && !broken) SetPhase(Phase.Hold);
                else SetPhase(Phase.Recover);
                return true;

            case Phase.Recover:
                End(true);
                return false;
        }

        return false;
    }

    private void SetPhase(Phase p)
    {
        phase = p;
        frame = 0;
        timer = 0f;

        if (Frames() == null || Frames().Length == 0)
            NextPhase(false);

        Apply();
    }

    private void Apply()
    {
        Sprite[] f = Frames();

        if (f == null || frame < 0 || frame >= f.Length || spriteRenderer == null || f[frame] == null)
            return;

        spriteRenderer.sprite = f[frame];
    }

    // =========================================================
    // BLOCKING  (called by PlayerHealth.TakeDamage)
    // =========================================================

    // Returns the damage that still goes through.
    public float Absorb(float rawDamage)
    {
        if (!IsGuarding)
            return rawDamage;

        bool perfect = guardTime <= perfectWindow;
        float through = perfect ? 0f : rawDamage * (1f - damageReduction);

        meter -= rawDamage * drainPerDamage * (perfect ? 0.25f : 1f);

        if (block != null && block.Length > 0)
            SetPhase(Phase.Block);

        if (meter <= 0f)
        {
            meter = 0f;
            broken = true;
            lockTimer = breakLockTime;
        }

        return through;
    }

    // =========================================================
    // END
    // =========================================================

    private void End(bool startCooldown)
    {
        phase = Phase.None;

        if (controller != null)
            controller.inputLocked = false;

        if (animator != null)
            animator.enabled = true;

        if (startCooldown)
            lockTimer = Mathf.Max(lockTimer, cooldownAfter);
    }

    // =========================================================
    // ON-SCREEN HINT
    // =========================================================

    private void OnGUI()
    {
        if (PlayerSkillHud.Enabled)
            return;

        if (Time.timeScale <= 0f || hold == null || hold.Length == 0)
            return;

        if (textStyle == null)
        {
            textStyle = new GUIStyle(GUI.skin.label);
            textStyle.fontStyle = FontStyle.Bold;
            textStyle.alignment = TextAnchor.MiddleLeft;
        }

        textStyle.fontSize = Mathf.RoundToInt(Screen.height * 0.028f);

        string text = "[" + guardKey + "]  Guard (hold)  -  " + (broken ? "BROKEN" : (IsActive ? "guarding" : "READY"));

        float x = Screen.width * 0.02f;
        float y = Screen.height * 0.85f;
        float width = Screen.width * 0.3f;
        float height = Screen.height * 0.045f;

        textStyle.normal.textColor = Color.black;
        GUI.Label(new Rect(x + 2f, y + 2f, width, height), text, textStyle);

        textStyle.normal.textColor = broken ? new Color(1f, 0.45f, 0.35f) : new Color(1f, 0.82f, 0.35f);
        GUI.Label(new Rect(x, y, width, height), text, textStyle);

        float barY = y + height;
        float barW = width * 0.6f;
        float fill = maxGuard <= 0f ? 1f : Mathf.Clamp01(meter / maxGuard);

        GUI.color = new Color(0f, 0f, 0f, 0.6f);
        GUI.DrawTexture(new Rect(x, barY, barW, 6f), Texture2D.whiteTexture);

        GUI.color = broken ? new Color(1f, 0.4f, 0.3f) : new Color(1f, 0.8f, 0.3f);
        GUI.DrawTexture(new Rect(x, barY, barW * fill, 6f), Texture2D.whiteTexture);

        GUI.color = Color.white;
    }
}
