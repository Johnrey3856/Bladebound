using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 5f;

    [Tooltip("Speed multiplier while slowed (Frost Witch trap).")]
    public float slowMultiplier = 0.5f;

    [Header("Jump")]
    public float jumpForce = 10f;
    public int maxJumps = 2;

    [Header("Dash")]
    public float dashSpeed = 12f;
    public float dashDuration = 0.15f;
    public float dashCooldown = 0.5f;

    [Header("Attack")]
    public float attack1Duration = 0.28f;
    public float attack2Duration = 0.27f;
    public float attack3Duration = 0.35f;

    [Tooltip("When (0-1) during each swing the damage lands. Match it to the hit frame of the animation.")]
    [Range(0.1f, 0.9f)] public float attack1HitPoint = 0.4f;
    [Range(0.1f, 0.9f)] public float attack2HitPoint = 0.4f;
    [Range(0.1f, 0.9f)] public float attack3HitPoint = 0.5f;

    [Tooltip("Walking speed while swinging (0 = feet planted, 1 = full speed).")]
    [Range(0f, 1f)] public float attackMoveMultiplier = 0.25f;

    [Header("References")]
    public Rigidbody2D rb;
    public Animator animator;
    public SpriteRenderer spriteRenderer;

    [Header("Ground Check")]
    public Transform groundCheck;
    public float groundCheckRadius = 0.2f;
    public LayerMask groundLayer;

    // =========================================================
    // NEW GROUND CHECK
    // =========================================================
    // This does NOT require a Tag or Layer.
    // It can detect ANY Collider2D underneath the player.
    // =========================================================

    [Header("Any Ground Check")]
    public float groundCheckDistance = 0.15f;

    [Header("Attack References")]
    public Transform attackPoint;
    public SlashDamage slashDamage;

    [Header("Footstep Sound")]
    public float footstepInterval = 0.35f;

    private float footstepTimer;


    // ==========================================
    // MOVEMENT VARIABLES
    // ==========================================

    private float horizontalInput;

    private bool isGrounded;

    private bool wasGrounded;

    private bool isDashing;
    private bool isAttacking;

    private float dashTimer;
    private float slowTimer;
    private float knockbackTimer;

    // Set by PlayerSpecialAttack while the special attack plays: no moving, jumping, dashing or attacking
    [System.NonSerialized] public bool inputLocked;
    private float airTime;
    private float jumpLockTimer;
    private Collider2D bodyCollider;
    private ContactFilter2D groundFilter;
    private readonly RaycastHit2D[] groundHits = new RaycastHit2D[8];
    private float dashCooldownTimer;

    private int jumpCount = 0;


    // ==========================================
    // ATTACK VARIABLES
    // ==========================================

    private int currentAttack = 0;

    private bool comboQueued = false;

    private float attackTimer;


    // ==========================================
    // AWAKE
    // ==========================================

    private void Awake()
    {
        if (rb == null)
            rb = GetComponent<Rigidbody2D>();

        if (animator == null)
            animator = GetComponent<Animator>();

        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        if (slashDamage == null)
            slashDamage = GetComponentInChildren<SlashDamage>();

        bodyCollider = GetComponent<Collider2D>();

        // GROUND_SINK_FIX: extend the capsule below the feet so the knight stands on top of the snow instead of sinking into it
        var cap = bodyCollider as CapsuleCollider2D;
        if (cap != null)
        {
            const float lower = 0.37f;
            cap.size = new Vector2(cap.size.x, cap.size.y + lower);
            cap.offset = new Vector2(cap.offset.x, cap.offset.y - lower * 0.5f);
        }

        groundFilter = new ContactFilter2D();
        groundFilter.useTriggers = false;
    }


    // ==========================================
    // UPDATE
    // ==========================================

    private void Update()
    {
        // During the special attack the player cannot move, jump, dash or attack
        if (inputLocked)
        {
            horizontalInput = 0f;

            CheckGround();
            CheckAnyGround();
            UpdateTimers();

            return;
        }

        ReadMovementInput();

        // Your original ground check stays here
        CheckGround();

        // NEW:
        // Check ANY collider underneath the warrior.
        CheckAnyGround();

        UpdateTimers();

        UpdateAnimation();


        // ======================================
        // FOOTSTEPS
        // ======================================

        HandleFootsteps();


        // ======================================
        // SPACE = JUMP / DOUBLE JUMP
        // ======================================

        if (Keyboard.current != null &&
            Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            Jump();
        }


        // ======================================
        // LEFT CLICK = ATTACK 1 / ATTACK 2
        // ======================================

        if (Mouse.current != null &&
            Mouse.current.leftButton.wasPressedThisFrame)
        {
            TryAttack();
        }


        // ======================================
        // RIGHT CLICK = ATTACK 3
        // ======================================

        if (Mouse.current != null &&
            Mouse.current.rightButton.wasPressedThisFrame)
        {
            TryAttack3();
        }


        // ======================================
        // LEFT SHIFT = DASH
        // ======================================

        if (Keyboard.current != null &&
            Keyboard.current.leftShiftKey.wasPressedThisFrame)
        {
            TryDash();
        }
    }


    // ==========================================
    // FIXED UPDATE
    // ==========================================

    private void FixedUpdate()
    {
        // ======================================
        // KNOCKBACK (movement input is paused briefly
        // so the push is not instantly cancelled)
        // ======================================

        if (knockbackTimer > 0f)
        {
            knockbackTimer -= Time.fixedDeltaTime;

            return;
        }

        // ======================================
        // DASH
        // ======================================

        if (isDashing)
        {
            float direction =
                spriteRenderer.flipX ? -1f : 1f;

            rb.linearVelocity = new Vector2(
                direction * dashSpeed,
                rb.linearVelocity.y
            );

            return;
        }


        // ======================================
        // NORMAL MOVEMENT
        // ======================================

        rb.linearVelocity = new Vector2(
            horizontalInput * moveSpeed * (slowTimer > 0f ? slowMultiplier : 1f) *
            (isAttacking ? attackMoveMultiplier : 1f),
            rb.linearVelocity.y
        );
    }


    // ==========================================
    // MOVEMENT INPUT
    // ==========================================

    private void ReadMovementInput()
    {
        horizontalInput = 0f;

        if (Keyboard.current == null)
            return;


        // A = LEFT
        if (Keyboard.current.aKey.isPressed)
        {
            horizontalInput = -1f;
        }


        // D = RIGHT
        if (Keyboard.current.dKey.isPressed)
        {
            horizontalInput = 1f;
        }


        // FACE LEFT
        if (horizontalInput < 0f && !isAttacking)
        {
            spriteRenderer.flipX = true;
        }


        // FACE RIGHT
        else if (horizontalInput > 0f && !isAttacking)
        {
            spriteRenderer.flipX = false;
        }
    }


    // ==========================================
    // FOOTSTEP SOUND
    // ==========================================

    private void HandleFootsteps()
    {
        bool isMoving =
            Mathf.Abs(horizontalInput) > 0.01f;


        // ======================================
        // DON'T PLAY FOOTSTEPS IF:
        //
        // - Not moving
        // - Not grounded
        // - Dashing
        // - Attacking
        // ======================================

        if (!isMoving ||
            !isGrounded ||
            isDashing ||
            isAttacking)
        {
            footstepTimer = 0f;

            return;
        }


        // ======================================
        // COUNTDOWN
        // ======================================

        footstepTimer -= Time.deltaTime;


        // ======================================
        // PLAY FOOTSTEP
        // ======================================

        if (footstepTimer <= 0f)
        {
            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.PlayFootstep();
            }

            footstepTimer = footstepInterval;
        }
    }


    // ==========================================
    // JUMP
    // ==========================================

    private void Jump()
    {
        if (isDashing)
            return;

        if (isAttacking)
            return;

        // Maximum of 2 jumps
        if (jumpCount >= maxJumps)
            return;

        // ======================================
        // SOUND
        // ======================================

        if (SoundManager.Instance != null)
        {
            // First jump
            if (jumpCount == 0)
            {
                SoundManager.Instance.PlayJump();
            }

            // Second jump
            else if (jumpCount == 1)
            {
                SoundManager.Instance.PlayDoubleJump();
            }
        }

        // ======================================
        // RESET VERTICAL VELOCITY
        // ======================================

        rb.linearVelocity = new Vector2(
            rb.linearVelocity.x,
            0f
        );

        // ======================================
        // PERFORM JUMP
        // ======================================

        rb.AddForce(
            Vector2.up * jumpForce,
            ForceMode2D.Impulse
        );

        // ======================================
        // COUNT JUMP
        // ======================================

        jumpCount++;

        // Ignore the ground for a moment so the jump animation can start
        jumpLockTimer = 0.12f;
        airTime = 1f;

        // Player is now in the air
        isGrounded = false;

        // ======================================
        // JUMP ANIMATION
        // ======================================

        if (animator != null)
        {
            if (HasAnimParam("jumpCount")) animator.SetInteger("jumpCount", jumpCount);   // 1 = take-off, 2 = double jump (characters that animate it)
            animator.ResetTrigger("jump");
            animator.SetTrigger("jump");
        }
    }


    // ==========================================
    // ORIGINAL GROUND CHECK
    // ==========================================
    // KEPT FROM YOUR ORIGINAL CODE.
    //
    // This still works if you want to use
    // your Ground Layer later.
    // ==========================================

    private void CheckGround()
    {
        // The old layer-based check was anchored at the player's centre, far above
        // the feet, so it never found the ground. CheckAnyGround() replaces it.
    }


    // ==========================================
    // NEW ANY COLLIDER GROUND CHECK
    // ==========================================
    //
    // This DOES NOT use:
    //
    // - Tag
    // - Ground Layer
    //
    // It detects ANY Collider2D below the warrior.
    // ==========================================

    private void CheckAnyGround()
    {
        wasGrounded = isGrounded;

        bool detected = false;

        // Not grounded while rising, or right after a jump
        if (bodyCollider != null && jumpLockTimer <= 0f && rb.linearVelocity.y <= 0.1f)
        {
            int count = bodyCollider.Cast(
                Vector2.down,
                groundFilter,
                groundHits,
                groundCheckDistance
            );

            for (int i = 0; i < count; i++)
            {
                Collider2D c = groundHits[i].collider;

                if (c == null || c.isTrigger)
                    continue;

                // Standing on an enemy is not ground
                if (c.CompareTag("Enemy"))
                    continue;

                // A wall is not ground
                if (groundHits[i].normal.y < 0.5f)
                    continue;

                detected = true;
                break;
            }
        }

        isGrounded = detected;

        if (isGrounded)
        {
            airTime = 0f;
            jumpCount = 0;
        }
        else
        {
            airTime += Time.deltaTime;
        }
    }

    // ==========================================
    // LANDING DETECTION
    // ==========================================

    private void OnCollisionEnter2D(Collision2D collision)
    {
        // Check all contact points
        foreach (ContactPoint2D contact in collision.contacts)
        {
            // Positive Y means the warrior landed ON TOP
            if (contact.normal.y > 0.5f)
            {
                jumpCount = 0;
                isGrounded = true;

                Debug.Log("LANDED - JUMP RESET");

                return;
            }
        }
    }


    // ==========================================
    // LEAVE GROUND
    // ==========================================

    private void OnCollisionExit2D(Collision2D collision)
    {
        // Don't immediately reset jump here.
        // Jump count should only reset when
        // the player actually lands.
        isGrounded = false;
    }


    // ==========================================
    // LEFT CLICK ATTACK
    // ==========================================

    private void TryAttack()
    {
        // If not attacking, start Attack 1
        if (!isAttacking)
        {
            if (isDashing)
                return;


            // Stop footstep timer
            footstepTimer = 0f;


            StartCoroutine(AttackCombo());

            return;
        }


        // If Attack 1 is currently playing,
        // another left click queues Attack 2.
        if (currentAttack == 1)
        {
            comboQueued = true;

            Debug.Log("ATTACK 2 QUEUED");
        }
    }


    // ==========================================
    // ATTACK 1 -> ATTACK 2
    // ==========================================

    private IEnumerator AttackCombo()
    {
        isAttacking = true;

        currentAttack = 1;

        comboQueued = false;


        // ======================================
        // ATTACK 1
        // ======================================

        PlayAttackAnimation(1);

        yield return StartCoroutine(
            AttackStep(attack1Duration, attack1HitPoint)
        );


        // ======================================
        // ATTACK 2
        // ======================================

        if (comboQueued)
        {
            comboQueued = false;

            currentAttack = 2;

            PlayAttackAnimation(2);

            yield return StartCoroutine(
                AttackStep(attack2Duration, attack2HitPoint)
            );
        }


        // ======================================
        // FINISH
        // ======================================

        FinishCombo();
    }


    // ==========================================
    // RIGHT CLICK ATTACK 3
    // ==========================================

    private void TryAttack3()
    {
        // Don't attack while dashing
        if (isDashing)
            return;


        // Don't start Attack 3 while another
        // attack is currently playing
        if (isAttacking)
            return;


        // Stop footstep timer
        footstepTimer = 0f;


        StartCoroutine(Attack3());
    }


    // ==========================================
    // ATTACK 3
    // ==========================================

    private IEnumerator Attack3()
    {
        isAttacking = true;

        currentAttack = 3;

        comboQueued = false;


        // Play Attack 3 animation
        PlayAttackAnimation(3);


        // Attack 3 duration
        yield return StartCoroutine(
            AttackStep(attack3Duration, attack3HitPoint)
        );


        // Finish
        FinishCombo();
    }


    // ==========================================
    // INDIVIDUAL ATTACK
    // ==========================================

    private IEnumerator AttackStep(float duration, float hitPoint)
    {
        attackTimer = 0f;

        bool damageDone = false;


        while (attackTimer < duration)
        {
            attackTimer += Time.deltaTime;


            // ==================================
            // DAMAGE MOMENT
            // ==================================

            if (!damageDone &&
                attackTimer >= duration * hitPoint)
            {
                DealAttackDamage();

                damageDone = true;
            }


            yield return null;
        }
    }


    // ==========================================
    // PLAY ATTACK ANIMATION + SOUND
    // ==========================================

    private void PlayAttackAnimation(int attackNumber)
    {
        if (animator == null)
            return;


        // Reset all attack triggers
        animator.ResetTrigger("attack1");

        animator.ResetTrigger("attack2");

        animator.ResetTrigger("attack3");


        // ======================================
        // ATTACK 1
        // ======================================

        if (attackNumber == 1)
        {
            animator.SetTrigger("attack1");


            // PLAY ATTACK 1 SOUND
            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.PlayAttack1();
            }


            Debug.Log("ATTACK 1");
        }


        // ======================================
        // ATTACK 2
        // ======================================

        else if (attackNumber == 2)
        {
            animator.SetTrigger("attack2");


            // PLAY ATTACK 2 SOUND
            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.PlayAttack2();
            }


            Debug.Log("ATTACK 2");
        }


        // ======================================
        // ATTACK 3
        // ======================================

        else if (attackNumber == 3)
        {
            animator.SetTrigger("attack3");


            // PLAY ATTACK 3 SOUND
            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.PlayAttack3();
            }


            Debug.Log("ATTACK 3");
        }
    }


    // ==========================================
    // DEAL DAMAGE
    // ==========================================

    private void DealAttackDamage()
    {
        if (slashDamage != null)
        {
            slashDamage.DealDamage(currentAttack);


            Debug.Log(
                "ATTACK " +
                currentAttack +
                " DEALT DAMAGE"
            );
        }
        else
        {
            Debug.LogWarning(
                "SlashDamage is NOT assigned!"
            );
        }
    }


    // ==========================================
    // FINISH ATTACK
    // ==========================================

    private void FinishCombo()
    {
        currentAttack = 0;

        comboQueued = false;

        isAttacking = false;

        attackTimer = 0f;

        Debug.Log("ATTACK FINISHED");
    }


    // ==========================================
    // DASH
    // ==========================================

    private void TryDash()
    {
        if (isDashing)
            return;

        if (dashCooldownTimer > 0f)
            return;

        if (isAttacking)
            return;


        // Stop footsteps
        footstepTimer = 0f;


        isDashing = true;

        dashTimer = dashDuration;

        dashCooldownTimer = dashCooldown;


        // ======================================
        // DASH SOUND
        // ======================================

        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlayDash();
        }


        Debug.Log("DASH!");
    }


    // ==========================================
    // ANIMATION
    // ==========================================

    private RuntimeAnimatorController cachedController;
    private readonly System.Collections.Generic.HashSet<string> animParams = new System.Collections.Generic.HashSet<string>();

    // True when the current animator controller has a parameter with this name
    private bool HasAnimParam(string paramName)
    {
        if (animator == null) return false;

        if (animator.runtimeAnimatorController != cachedController)
        {
            cachedController = animator.runtimeAnimatorController;
            animParams.Clear();
            foreach (AnimatorControllerParameter p in animator.parameters) animParams.Add(p.name);
        }

        return animParams.Contains(paramName);
    }

    private void UpdateAnimation()
    {
        if (animator == null)
            return;

        // Run animation only while the body is really moving
        // (not when pushing against a wall)
        bool isMoving =
            Mathf.Abs(horizontalInput) > 0.01f &&
            Mathf.Abs(rb.linearVelocity.x) > 0.05f;

        // A short grace time stops the jump pose flickering on tiny bumps
        bool groundedForAnimation = isGrounded || airTime < 0.08f;

        animator.SetBool("movement", isMoving);
        animator.SetBool("dash", isDashing);
        animator.SetBool("grounded", groundedForAnimation);

        // walk / run blend for characters that have it (the Warrior ignores this)
        if (HasAnimParam("speed"))
            animator.SetFloat("speed", Mathf.Abs(rb.linearVelocity.x) / Mathf.Max(0.01f, moveSpeed));
    }


    // ==========================================
    // TIMERS
    // ==========================================

    private void UpdateTimers()
    {
        // JUMP LOCK
        if (jumpLockTimer > 0f)
        {
            jumpLockTimer -= Time.deltaTime;
        }

        // SLOW EFFECT
        if (slowTimer > 0f)
        {
            slowTimer -= Time.deltaTime;
        }

        // DASH COOLDOWN
        if (dashCooldownTimer > 0f)
        {
            dashCooldownTimer -= Time.deltaTime;
        }


        // DASH TIMER
        if (isDashing)
        {
            dashTimer -= Time.deltaTime;


            if (dashTimer <= 0f)
            {
                isDashing = false;
            }
        }
    }


    // ==========================================
    // GIZMOS
    // ==========================================

    private void OnDrawGizmosSelected()
    {
        // ======================================
        // ORIGINAL GROUND CHECK GIZMO
        // ======================================

        if (groundCheck != null)
        {
            Gizmos.color = Color.yellow;

            Gizmos.DrawWireSphere(
                groundCheck.position,
                groundCheckRadius
            );


            // ==================================
            // NEW ANY-COLLIDER RAY
            // ==================================

            Gizmos.color = Color.green;

            Gizmos.DrawLine(
                groundCheck.position,
                groundCheck.position +
                Vector3.down * groundCheckDistance
            );
        }
    }

    // ==========================================
    // SLOW (called by Frost Witch trap via SendMessage)
    // ==========================================

    public void ApplySlow(float duration)
    {
        slowTimer = Mathf.Max(slowTimer, duration);
    }

    // ==========================================
    // KNOCKBACK (called by enemies when they push the player)
    // ==========================================

    public void ApplyKnockback(Vector2 velocity, float duration)
    {
        if (rb == null)
            return;

        isDashing = false;

        rb.linearVelocity = velocity;

        knockbackTimer = duration;
    }

    // ==========================================
    // CANCEL ATTACK (called when the player is hit)
    // ==========================================

    public void CancelAttack()
    {
        if (!isAttacking)
            return;

        StopAllCoroutines();

        if (animator != null)
        {
            animator.ResetTrigger("attack1");
            animator.ResetTrigger("attack2");
            animator.ResetTrigger("attack3");
        }

        FinishCombo();
    }

    // ==========================================
    // READ-ONLY STATE (used by the special attack)
    // ==========================================

    public bool IsGrounded { get { return isGrounded; } }

    public bool IsBusy { get { return isAttacking || isDashing; } }
}