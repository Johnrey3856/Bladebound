using System.Collections;
using UnityEngine;

public class FrostWitchAI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform player;
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private Animator animator;
    [SerializeField] private Transform graphics;

    [Header("Attack Points")]
    [SerializeField] private Transform attackPoint;
    [SerializeField] private Transform icicleLanceHitbox;

    [Header("Attack Prefabs")]
    [SerializeField] private GameObject iceBoltPrefab;
    [SerializeField] private GameObject frostTrapPrefab;
    [SerializeField] private GameObject iceLancePrefab;

    [Header("Detection")]
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private float detectionRange = 14f;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 2.5f;
    [SerializeField] private float preferredMinDistance = 7f;
    [SerializeField] private float preferredMaxDistance = 10f;

    [Header("Frost Nova")]
    [SerializeField] private float emergencyDistance = 3f;

    [Header("Health")]
    [SerializeField] private float maxHealth = 150f;

    [Header("Damage")]
    [SerializeField] private float iceBoltDamage = 15f;
    [SerializeField] private float frostTrapDamage = 25f;
    [SerializeField] private float iceLanceDamage = 20f;
    [SerializeField] private float frostNovaDamage = 30f;

    [Header("Cooldowns")]
    [SerializeField] private float iceBoltCooldownDuration = 2.5f;
    [SerializeField] private float frostTrapCooldownDuration = 6f;
    [SerializeField] private float iceLanceCooldownDuration = 5f;
    [SerializeField] private float frostNovaCooldownDuration = 8f;

    [Header("Ice Lance Sequence")]
    [SerializeField] private int iceLanceCount = 5;
    [SerializeField] private float iceLanceSpacing = 1f;
    [SerializeField] private float iceLanceInterval = 0.12f;

    private float iceBoltCooldown;
    private float frostTrapCooldown;
    private float iceLanceCooldown;
    private float frostNovaCooldown;

    private float currentHealth;

    private bool isAttacking;
    private bool isHurt;
    private bool isDead;

    // =========================================================
    // AWAKE
    // =========================================================

    private void Awake()
    {
        if (rb == null)
            rb = GetComponent<Rigidbody2D>();

        // Animator is on FrostWitchGraphics.
        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (graphics == null)
            graphics = transform.Find("FrostWitchGraphics");

        if (attackPoint == null)
            attackPoint = transform.Find("AttackPoint");

        if (icicleLanceHitbox == null)
            icicleLanceHitbox =
                transform.Find("IcicleLanceHitbox");

        currentHealth = maxHealth;

        if (rb == null)
            Debug.LogError(
                "[Frost Witch] Rigidbody2D missing."
            );

        if (animator == null)
        {
            Debug.LogError(
                "[Frost Witch] Animator not found. " +
                "It should be on FrostWitchGraphics."
            );
        }

        if (graphics == null)
            Debug.LogWarning(
                "[Frost Witch] FrostWitchGraphics missing."
            );

        if (attackPoint == null)
            Debug.LogWarning(
                "[Frost Witch] AttackPoint missing."
            );

        if (icicleLanceHitbox == null)
        {
            Debug.LogError(
                "[Frost Witch] IcicleLanceHitbox missing."
            );
        }
    }

    // =========================================================
    // START
    // =========================================================

    private void Start()
    {
        FindPlayer();

        Debug.Log(
            "[Frost Witch] AI started."
        );
    }

    // =========================================================
    // UPDATE
    // =========================================================

    private void Update()
    {
        if (isDead)
            return;

        UpdateCooldowns();

        if (player == null)
        {
            FindPlayer();

            if (player == null)
                return;
        }

        // =====================================================
        // HURT LOCK
        // =====================================================

        if (isHurt)
        {
            StopMoving();

            return;
        }

        // =====================================================
        // CASTING LOCK
        // =====================================================

        if (isAttacking)
        {
            StopMoving();
            FacePlayer();

            return;
        }

        // =====================================================
        // DISTANCE
        // =====================================================

        float distance =
            Vector2.Distance(
                transform.position,
                player.position
            );

        // =====================================================
        // PLAYER OUTSIDE DETECTION
        // =====================================================

        if (distance > detectionRange)
        {
            StopMoving();

            return;
        }

        // =====================================================
        // NORMAL COMBAT
        // =====================================================

        HandleCombat(distance);
    }

    // =========================================================
    // COOLDOWNS
    // =========================================================

    private void UpdateCooldowns()
    {
        if (iceBoltCooldown > 0f)
            iceBoltCooldown -= Time.deltaTime;

        if (frostTrapCooldown > 0f)
            frostTrapCooldown -= Time.deltaTime;

        if (iceLanceCooldown > 0f)
            iceLanceCooldown -= Time.deltaTime;

        if (frostNovaCooldown > 0f)
            frostNovaCooldown -= Time.deltaTime;
    }

    // =========================================================
    // FIND PLAYER
    // =========================================================

    private void FindPlayer()
    {
        GameObject playerObject =
            GameObject.FindGameObjectWithTag(
                playerTag
            );

        if (playerObject != null)
        {
            player =
                playerObject.transform;

            Debug.Log(
                $"[Frost Witch] Player found: {player.name}"
            );
        }
        else
        {
            Debug.LogWarning(
                "[Frost Witch] Player not found."
            );
        }
    }

    // =========================================================
    // COMBAT
    // =========================================================

    private void HandleCombat(float distance)
    {
        // =====================================================
        // EMERGENCY RANGE
        // =====================================================

        if (distance <= emergencyDistance)
        {
            if (frostNovaCooldown <= 0f)
            {
                UseFrostNova();
            }
            else
            {
                RetreatFromPlayer();
            }

            return;
        }

        // =====================================================
        // TOO FAR
        // =====================================================

        if (distance > preferredMaxDistance)
        {
            MoveTowardPlayer();

            return;
        }

        // =====================================================
        // TOO CLOSE
        // =====================================================

        if (distance < preferredMinDistance)
        {
            RetreatFromPlayer();

            return;
        }

        // =====================================================
        // IDEAL RANGE
        // =====================================================

        StopMoving();

        TryAttack();
    }

    // =========================================================
    // ATTACK SELECTION
    // =========================================================

    private void TryAttack()
    {
        int availableAttacks = 0;

        if (iceBoltCooldown <= 0f)
            availableAttacks++;

        if (frostTrapCooldown <= 0f)
            availableAttacks++;

        if (iceLanceCooldown <= 0f)
            availableAttacks++;

        if (availableAttacks == 0)
            return;

        int choice =
            Random.Range(
                0,
                availableAttacks
            );

        if (iceBoltCooldown <= 0f)
        {
            if (choice == 0)
            {
                UseIceBolt();
                return;
            }

            choice--;
        }

        if (frostTrapCooldown <= 0f)
        {
            if (choice == 0)
            {
                UseFrostTrap();
                return;
            }

            choice--;
        }

        if (iceLanceCooldown <= 0f)
        {
            UseIceLance();
        }
    }

    // =========================================================
    // ICE BOLT
    // =========================================================

    private void UseIceBolt()
    {
        if (isDead || isHurt)
            return;

        isAttacking = true;

        StopMoving();

        iceBoltCooldown =
            iceBoltCooldownDuration;

        FacePlayer();

        if (animator != null)
        {
            animator.ResetTrigger("Hurt");

            animator.SetTrigger(
                "AttackIceBolt"
            );
        }

        Debug.Log(
            "[Frost Witch] Uses ICE BOLT."
        );
    }

    // =========================================================
    // FROST TRAP
    // =========================================================

    private void UseFrostTrap()
    {
        if (isDead || isHurt)
            return;

        isAttacking = true;

        StopMoving();

        frostTrapCooldown =
            frostTrapCooldownDuration;

        FacePlayer();

        if (animator != null)
        {
            animator.ResetTrigger("Hurt");

            animator.SetTrigger(
                "AttackFrostTrap"
            );
        }

        Debug.Log(
            "[Frost Witch] Uses FROST TRAP."
        );
    }

    // =========================================================
    // ICE LANCE
    // =========================================================

    private void UseIceLance()
    {
        if (isDead || isHurt)
            return;

        isAttacking = true;

        StopMoving();

        iceLanceCooldown =
            iceLanceCooldownDuration;

        FacePlayer();

        if (animator != null)
        {
            animator.ResetTrigger("Hurt");

            animator.SetTrigger(
                "AttackIceLance"
            );
        }

        Debug.Log(
            "[Frost Witch] Uses ICE LANCE."
        );
    }

    // =========================================================
    // FROST NOVA
    // =========================================================

    private void UseFrostNova()
    {
        if (isDead || isHurt)
            return;

        if (player == null)
            return;

        float distance =
            Vector2.Distance(
                transform.position,
                player.position
            );

        // Nova is ONLY allowed inside emergency range.
        if (distance > emergencyDistance)
            return;

        isAttacking = true;

        StopMoving();

        frostNovaCooldown =
            frostNovaCooldownDuration;

        FacePlayer();

        if (animator != null)
        {
            animator.ResetTrigger("Hurt");

            animator.SetTrigger(
                "AttackFrostNova"
            );
        }

        Debug.Log(
            "[Frost Witch] Uses FROST NOVA."
        );
    }

    // =========================================================
    // MOVEMENT
    // =========================================================

    private void MoveTowardPlayer()
    {
        if (player == null)
            return;

        if (isAttacking || isHurt || isDead)
            return;

        float direction =
            Mathf.Sign(
                player.position.x -
                transform.position.x
            );

        Move(direction);
    }

    private void RetreatFromPlayer()
    {
        if (player == null)
            return;

        if (isAttacking || isHurt || isDead)
            return;

        float direction =
            Mathf.Sign(
                transform.position.x -
                player.position.x
            );

        Move(direction);
    }

    private void Move(float direction)
    {
        if (rb == null)
            return;

        if (isAttacking || isHurt || isDead)
            return;

        rb.linearVelocity =
            new Vector2(
                direction * moveSpeed,
                rb.linearVelocity.y
            );

        if (animator != null)
        {
            animator.SetBool(
                "IsMoving",
                true
            );
        }

        FaceDirection(direction);
    }

    private void StopMoving()
    {
        if (rb != null)
        {
            rb.linearVelocity =
                new Vector2(
                    0f,
                    rb.linearVelocity.y
                );
        }

        if (animator != null)
        {
            animator.SetBool(
                "IsMoving",
                false
            );
        }
    }

    // =========================================================
    // FACING
    // =========================================================

    private void FacePlayer()
    {
        if (player == null)
            return;

        float direction =
            Mathf.Sign(
                player.position.x -
                transform.position.x
            );

        FaceDirection(direction);
    }

    private void FaceDirection(float direction)
    {
        if (graphics == null)
            return;

        if (Mathf.Abs(direction) < 0.01f)
            return;

        Vector3 scale =
            graphics.localScale;

        scale.x =
            Mathf.Abs(scale.x) *
            direction;

        graphics.localScale =
            scale;
    }

    // =========================================================
    // ATTACK END
    // =========================================================

    // Called by Animation Event at the FINAL FRAME
    // of attack animations.
    public void EndAttack()
    {
        if (isDead)
            return;

        // IMPORTANT:
        // If the attack was interrupted by Hurt,
        // don't allow an old animation event to
        // accidentally cancel the Hurt state.
        if (isHurt)
            return;

        isAttacking = false;

        StopMoving();

        Debug.Log(
            "[Frost Witch] Cast finished. " +
            "Movement unlocked."
        );
    }

    // =========================================================
    // HURT
    // =========================================================

    public void EndHurt()
    {
        if (isDead)
            return;

        isHurt = false;

        Debug.Log(
            "[Frost Witch] Hurt animation finished."
        );

        if (player == null)
        {
            return;
        }

        float distance =
            Vector2.Distance(
                transform.position,
                player.position
            );

        // =====================================================
        // PLAYER IS DANGEROUSLY CLOSE
        // =====================================================

        if (distance <= emergencyDistance &&
            frostNovaCooldown <= 0f)
        {
            Debug.Log(
                "[Frost Witch] Player is too close " +
                "after being hit. Preparing Frost Nova."
            );

            UseFrostNova();

            return;
        }

        // =====================================================
        // PLAYER IS TOO CLOSE BUT NOVA IS ON COOLDOWN
        // =====================================================

        if (distance < preferredMinDistance)
        {
            Debug.Log(
                "[Frost Witch] Player is too close. " +
                "Retreating after Hurt."
            );

            RetreatFromPlayer();

            return;
        }

        // =====================================================
        // SAFE DISTANCE
        // =====================================================

        Debug.Log(
            "[Frost Witch] Resuming normal combat."
        );
    }

    // =========================================================
    // ICE BOLT INITIALIZATION
    // =========================================================

    public void InitializeIceBolt(
        GameObject boltObject)
    {
        if (boltObject == null)
            return;

        FrostWitchProjectile projectile =
            boltObject.GetComponent<FrostWitchProjectile>();

        if (projectile == null)
        {
            Debug.LogError(
                "[Frost Witch] Ice Bolt prefab " +
                "has no FrostWitchProjectile."
            );

            return;
        }

        if (player == null)
            return;

        Vector2 direction =
            (
                player.position -
                boltObject.transform.position
            ).normalized;

        projectile.Initialize(
            direction,
            iceBoltDamage,
            transform
        );

        Debug.Log(
            "[Frost Witch] Ice Bolt released."
        );
    }

    // =========================================================
    // ICE LANCE
    // =========================================================

    public void ActivateIceLance()
    {
        if (player == null)
        {
            Debug.LogWarning(
                "[Frost Witch] Cannot cast Ice Lance. " +
                "Player not found."
            );

            return;
        }

        if (iceLancePrefab == null)
        {
            Debug.LogError(
                "[Frost Witch] Ice Lance prefab missing."
            );

            return;
        }

        if (icicleLanceHitbox == null)
        {
            Debug.LogError(
                "[Frost Witch] IcicleLanceHitbox missing."
            );

            return;
        }

        Vector3 spawnPosition =
            icicleLanceHitbox.position;

        float horizontalDifference =
            player.position.x -
            spawnPosition.x;

        float directionX =
            Mathf.Sign(horizontalDifference);

        if (directionX == 0f)
            directionX = 1f;

        Vector2 direction =
            new Vector2(
                directionX,
                0f
            );

        GameObject wave =
            Instantiate(
                iceLancePrefab,
                spawnPosition,
                Quaternion.identity
            );

        wave.transform.SetParent(null);

        FrostWitchIceLanceWave lance =
            wave.GetComponent<FrostWitchIceLanceWave>();

        if (lance != null)
        {
            lance.Initialize(
                direction,
                iceLanceDamage,
                transform
            );
        }
        else
        {
            Debug.LogError(
                "[Frost Witch] Ice Lance prefab " +
                "does not contain " +
                "FrostWitchIceLanceWave."
            );
        }

        Debug.Log(
            "[Frost Witch] Ice Lance released " +
            "toward the player."
        );
    }

    private IEnumerator SpawnIceLanceSequence()
    {
        if (player == null)
            yield break;

        if (icicleLanceHitbox == null)
            yield break;

        Vector3 origin =
            icicleLanceHitbox.position;

        float direction =
            Mathf.Sign(
                player.position.x -
                transform.position.x
            );

        for (int i = 0;
             i < iceLanceCount;
             i++)
        {
            Vector3 spawnPosition =
                origin +
                Vector3.right *
                direction *
                (
                    iceLanceSpacing * i
                );

            GameObject lance =
                Instantiate(
                    iceLancePrefab,
                    spawnPosition,
                    Quaternion.identity
                );

            Vector3 lanceScale =
                lance.transform.localScale;

            lanceScale.x =
                Mathf.Abs(lanceScale.x) *
                direction;

            lance.transform.localScale =
                lanceScale;

            FrostWitchHitbox hitbox =
                lance.GetComponent<FrostWitchHitbox>();

            if (hitbox != null)
            {
                hitbox.SetDamage(
                    iceLanceDamage
                );
            }

            yield return new WaitForSeconds(
                iceLanceInterval
            );
        }
    }

    // =========================================================
    // DAMAGE
    // =========================================================

    public void TakeDamage(float damage)
    {
        if (isDead)
            return;

        currentHealth -= damage;

        Debug.Log(
            $"[Frost Witch] Took {damage} damage. " +
            $"HP: {currentHealth}/{maxHealth}"
        );

        if (currentHealth <= 0f)
        {
            Die();

            return;
        }

        // =====================================================
        // INTERRUPT CURRENT ATTACK
        // =====================================================

        isAttacking = false;

        // =====================================================
        // ENTER HURT STATE
        // =====================================================

        isHurt = true;

        StopMoving();

        // =====================================================
        // CLEAR OLD ATTACK TRIGGERS
        // =====================================================

        if (animator != null)
        {
            animator.ResetTrigger(
                "AttackIceBolt"
            );

            animator.ResetTrigger(
                "AttackFrostTrap"
            );

            animator.ResetTrigger(
                "AttackIceLance"
            );

            animator.ResetTrigger(
                "AttackFrostNova"
            );

            animator.ResetTrigger(
                "Hurt"
            );

            animator.SetTrigger(
                "Hurt"
            );
        }

        Debug.Log(
            "[Frost Witch] Attack interrupted. " +
            "Entering HURT state."
        );
    }

    // =========================================================
    // DEATH
    // =========================================================

    private void Die()
    {
        if (isDead)
            return;

        isDead = true;

        isAttacking = false;
        isHurt = false;

        StopMoving();

        if (animator != null)
        {
            animator.ResetTrigger(
                "Hurt"
            );

            animator.SetTrigger(
                "Die"
            );
        }

        Debug.Log(
            "[Frost Witch] Died."
        );

        Destroy(
            gameObject,
            2f
        );
    }

    // =========================================================
    // PUBLIC HELPERS
    // =========================================================

    public Vector3 GetPlayerPosition()
    {
        if (player != null)
            return player.position;

        return transform.position;
    }

    public float GetIceBoltDamage()
    {
        return iceBoltDamage;
    }

    public float GetFrostTrapDamage()
    {
        return frostTrapDamage;
    }

    public float GetIceLanceDamage()
    {
        return iceLanceDamage;
    }

    public float GetFrostNovaDamage()
    {
        return frostNovaDamage;
    }

    // =========================================================
    // DEBUG
    // =========================================================

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.white;

        Gizmos.DrawWireSphere(
            transform.position,
            detectionRange
        );

        Gizmos.color = Color.yellow;

        Gizmos.DrawWireSphere(
            transform.position,
            preferredMinDistance
        );

        Gizmos.color = Color.cyan;

        Gizmos.DrawWireSphere(
            transform.position,
            preferredMaxDistance
        );

        Gizmos.color = Color.red;

        Gizmos.DrawWireSphere(
            transform.position,
            emergencyDistance
        );
    }

    // =========================================================
    // HEALTH GETTERS (used by EnemyHealthBar)
    // =========================================================

    public float GetCurrentHealth()
    {
        return currentHealth;
    }

    public float GetMaxHealth()
    {
        return maxHealth;
    }
}