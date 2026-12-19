using UnityEngine;
using UnityEngine.InputSystem;

// =============================================================
// PLAYER SPECIAL ATTACK  -  TORNADO STRIKE  (press E)
//
// 1. WIND UP   - the warrior gathers wind
// 2. SLASH     - the warrior lunges and releases a wind crescent
//                (TornadoWind flies forward and damages every enemy
//                 it passes through)
// 3. RECOVERY  - the warrior returns to a ready stance
//
// While casting the warrior cannot move or attack, and (by default)
// cannot be hurt. After the cast there is a cooldown.
//
// Everything (damage, cooldown, speed, frames, timings) is in the
// TornadoStrikeData asset assigned to "Skill".
// =============================================================

public class PlayerSpecialAttack : MonoBehaviour
{
    [Header("Skill")]
    public TornadoStrikeData skill;

    [Header("Key")]
    public Key castKey = Key.E;

    // BERSERKER_TORNADO: while berserker is active (when the cast starts) the berserker version of the skill is used
    private TornadoStrikeData castSkill;
    private static TornadoStrikeData berserkerSkill;

    private TornadoStrikeData Skill
    {
        get { return castSkill != null ? castSkill : skill; }
    }

    private TornadoStrikeData ChooseSkill()
    {
        if (BerserkerMode.Active)
        {
            if (berserkerSkill == null)
                berserkerSkill = Resources.Load<TornadoStrikeData>("BerserkerTornadoStrike");

            if (berserkerSkill != null)
                return berserkerSkill;
        }

        return skill;
    }

    private enum Phase { None, WindUp, Slash, Recovery }

    private Phase phase = Phase.None;
    private int frame;
    private float timer;
    private float cooldownTimer;

    // While casting the warrior hangs in place (also in mid-air), then gravity comes back
    private float savedGravityScale;
    private bool hovering;

    private PlayerController controller;
    private PlayerHealth health;
    private SpriteRenderer spriteRenderer;
    private Animator animator;
    private Rigidbody2D rb;
    private SlashDamage slash;

    private GUIStyle textStyle;

    public bool IsCasting { get { return phase != Phase.None; } }
    public float CooldownRemaining { get { return Mathf.Max(0f, cooldownTimer); } }
    public float Cooldown01 { get { return (Skill == null || Skill.cooldown <= 0f) ? 1f : 1f - Mathf.Clamp01(cooldownTimer / Skill.cooldown); } }

    private void Awake()
    {
        controller = GetComponent<PlayerController>();
        health = GetComponent<PlayerHealth>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();
        rb = GetComponent<Rigidbody2D>();
        slash = GetComponentInChildren<SlashDamage>();
    }

    private void OnDisable()
    {
        if (IsCasting)
            EndCast(false);
    }

    private void Update()
    {
        if (Skill == null)
            return;

        if (cooldownTimer > 0f)
            cooldownTimer -= Time.deltaTime;

        if (IsCasting)
        {
            // dying (or anything else that stops the player) cancels the cast
            if (health != null && health.IsDead())
            {
                EndCast(false);
                return;
            }

            StepCast(Time.deltaTime);
            return;
        }

        if (Keyboard.current != null && Keyboard.current[castKey].wasPressedThisFrame)
            TryCast();
    }

    // =========================================================
    // START
    // =========================================================

    public bool TryCast()
    {
        if (Skill == null || IsCasting)
            return false;

        if (cooldownTimer > 0f)
            return false;

        if (Time.timeScale <= 0f)
            return false;

        if (health != null && health.IsDead())
            return false;

        if (controller == null || !controller.enabled)
            return false;

        // works on the ground AND in mid-air, but not in the middle of an attack or dash
        if (controller.IsBusy)
            return false;

        BeginCast();

        return true;
    }

    private void BeginCast()
    {
        castSkill = ChooseSkill();

        phase = Phase.WindUp;
        frame = 0;
        timer = 0f;

        controller.inputLocked = true;

        // Hang in place for the cast: no sideways movement and, in mid-air, no falling
        if (rb != null)
        {
            savedGravityScale = rb.gravityScale;
            rb.gravityScale = 0f;
            rb.linearVelocity = Vector2.zero;
            hovering = true;
        }

        // the Skill frames are drawn by hand, so the normal animator pauses
        if (animator != null)
            animator.enabled = false;

        if (Skill.invincibleWhileCasting && health != null)
            health.SetInvincible(true);

        // an empty phase is simply skipped
        if (CurrentFrames() == null || CurrentFrames().Length == 0)
        {
            if (!NextPhase())
                return;
        }

        ApplyFrame();
    }

    // =========================================================
    // THE CAST (a small frame-by-frame state machine)
    // =========================================================

    // Public so the cast can also be stepped by hand (testing).
    public void StepCast(float dt)
    {
        timer += dt;

        while (IsCasting)
        {
            float frameTime = FrameTime();

            if (timer < frameTime)
                break;

            timer -= frameTime;
            frame++;

            Sprite[] frames = CurrentFrames();

            if (frames == null || frame >= frames.Length)
            {
                if (!NextPhase())
                    return;
            }
            else
            {
                OnFrameShown();
            }

            ApplyFrame();
        }
    }

    // Returns false when the whole cast is over.
    private bool NextPhase()
    {
        while (true)
        {
            if (phase == Phase.WindUp)
                phase = Phase.Slash;
            else if (phase == Phase.Slash)
                phase = Phase.Recovery;
            else
            {
                EndCast(true);
                return false;
            }

            frame = 0;
            timer = 0f;

            Sprite[] frames = CurrentFrames();

            if (frames == null || frames.Length == 0)
                continue;

            // if the slash has only one frame, release the wind right away
            if (phase == Phase.Slash && frames.Length < 2)
                ReleaseWind();

            return true;
        }
    }

    // The wind is released on the second slash frame (the lunge)
    private void OnFrameShown()
    {
        if (phase == Phase.Slash && frame == 1)
            ReleaseWind();
    }

    private Sprite[] CurrentFrames()
    {
        if (Skill == null)
            return null;

        switch (phase)
        {
            case Phase.WindUp: return Skill.windUp;
            case Phase.Slash: return Skill.slashBody;
            case Phase.Recovery: return Skill.recovery;
        }

        return null;
    }

    private float FrameTime()
    {
        switch (phase)
        {
            case Phase.WindUp: return Mathf.Max(0.01f, Skill.windUpFrameTime);
            case Phase.Slash: return Mathf.Max(0.01f, Skill.slashFrameTime);
            case Phase.Recovery: return Mathf.Max(0.01f, Skill.recoveryFrameTime);
        }

        return 0.05f;
    }

    private void ApplyFrame()
    {
        Sprite[] frames = CurrentFrames();

        if (frames == null || frame < 0 || frame >= frames.Length || spriteRenderer == null)
            return;

        spriteRenderer.sprite = frames[frame];
    }

    // =========================================================
    // THE WIND
    // =========================================================

    private void ReleaseWind()
    {
        float direction = (spriteRenderer != null && spriteRenderer.flipX) ? -1f : 1f;
        float scale = Mathf.Abs(transform.lossyScale.x);

        GameObject windObject = new GameObject("Tornado Wind");

        windObject.transform.position =
            transform.position + new Vector3(direction * Skill.spawnForward, 0.1f, 0f);

        LayerMask enemies = slash != null
            ? slash.enemyLayer
            : (LayerMask)LayerMask.GetMask("Enemy");

        TornadoWind wind = windObject.AddComponent<TornadoWind>();
        wind.Launch(Skill, new Vector2(direction, 0f), scale, enemies);
    }

    // =========================================================
    // END
    // =========================================================

    private void EndCast(bool startCooldown)
    {
        phase = Phase.None;

        if (controller != null)
            controller.inputLocked = false;

        // gravity comes back (in mid-air the warrior now falls again)
        if (hovering && rb != null)
        {
            rb.gravityScale = savedGravityScale;
            hovering = false;
        }

        // the normal animation takes over again
        if (animator != null)
            animator.enabled = true;

        if (Skill != null && Skill.invincibleWhileCasting && health != null)
            health.SetInvincible(false);

        if (startCooldown && Skill != null)
            cooldownTimer = Skill.cooldown;

        castSkill = null;
    }

    // =========================================================
    // ON-SCREEN HINT
    // =========================================================

    private void OnGUI()
    {
        if (PlayerSkillHud.Enabled)
            return;

        // the pause menu and the death screen stop time; this on-screen text is drawn ABOVE every
        // menu, so it must hide itself while the game is stopped
        if (Time.timeScale <= 0f)
            return;

        if (Skill == null)
            return;

        if (textStyle == null)
        {
            textStyle = new GUIStyle(GUI.skin.label);
            textStyle.fontStyle = FontStyle.Bold;
            textStyle.alignment = TextAnchor.MiddleLeft;
        }

        textStyle.fontSize = Mathf.RoundToInt(Screen.height * 0.028f);

        bool ready = !IsCasting && cooldownTimer <= 0f;

        string text = "[" + castKey + "]  Tornado Strike  -  ";

        if (IsCasting)
            text += "casting";
        else if (ready)
            text += "READY";
        else
            text += CooldownRemaining.ToString("0.0") + "s";

        float x = Screen.width * 0.02f;
        float y = Screen.height * 0.93f;
        float width = Screen.width * 0.3f;
        float height = Screen.height * 0.045f;

        textStyle.normal.textColor = Color.black;
        GUI.Label(new Rect(x + 2f, y + 2f, width, height), text, textStyle);

        textStyle.normal.textColor = ready ? new Color(0.45f, 0.85f, 1f) : new Color(0.8f, 0.8f, 0.8f);
        GUI.Label(new Rect(x, y, width, height), text, textStyle);

        // cooldown bar
        float barY = y + height;
        float barW = width * 0.6f;
        float fill = Skill.cooldown <= 0f ? 1f : 1f - Mathf.Clamp01(cooldownTimer / Skill.cooldown);

        GUI.color = new Color(0f, 0f, 0f, 0.6f);
        GUI.DrawTexture(new Rect(x, barY, barW, 6f), Texture2D.whiteTexture);

        GUI.color = ready ? new Color(0.45f, 0.85f, 1f) : new Color(0.6f, 0.6f, 0.7f);
        GUI.DrawTexture(new Rect(x, barY, barW * fill, 6f), Texture2D.whiteTexture);

        GUI.color = Color.white;
    }
}
