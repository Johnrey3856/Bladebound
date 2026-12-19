using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FrostFangAI : MonoBehaviour
{
    // ============================================================
    // ENUMS
    // ============================================================

    private enum BossState
    {
        Idle,
        Chasing,
        Attacking,
        Charging,
        Hurt,
        Recovering,
        Dead
    }


    private enum AttackType
    {
        None,
        HeavySmash,
        Shockwave,
        Boulder,
        IceRain,
        IceShards,
        Charge
    }


    // ============================================================
    // CORE REFERENCES
    // ============================================================

    [Header("Core References")]

    [SerializeField]
    private Animator animator;

    [SerializeField]
    private Rigidbody2D rb;

    [SerializeField]
    private Transform graphics;


    // ============================================================
    // DETECTION
    // ============================================================

    [Header("Player Detection")]

    [SerializeField]
    private Transform detectionPoint;

    [SerializeField]
    private float detectionRange = 18f;

    [SerializeField]
    private string playerTag = "Player";


    // ============================================================
    // MOVEMENT
    // ============================================================

    [Header("Movement")]

    [SerializeField]
    private float moveSpeed = 2.5f;

    [SerializeField]
    private float attackStopDistance = 3f;


    // ============================================================
    // ATTACK POINTS
    // ============================================================

    [Header("Attack Points")]

    [SerializeField]
    private Transform smashPoint;

    [SerializeField]
    private Transform shockwavePoint;

    [SerializeField]
    private Transform boulderPoint;

    [SerializeField]
    private Transform iciclePoint;

    [SerializeField]
    private Transform chargePoint;


    // ============================================================
    // HITBOXES
    // ============================================================

    [Header("Hitboxes")]

    [SerializeField]
    private Collider2D smashHitbox;

    [SerializeField]
    private Collider2D chargeHitbox;

    [SerializeField]
    private Collider2D bodyHitbox;


    // ============================================================
    // PREFABS
    // ============================================================

    [Header("Projectile / Effect Prefabs")]

    [SerializeField]
    private GameObject boulderPrefab;

    [SerializeField]
    private GameObject shockwavePrefab;

    [SerializeField]
    private GameObject fallingIcePrefab;

    [SerializeField]
    private GameObject iceRainPrefab;

    [SerializeField]
    private GameObject iceShardsPrefab;

    [SerializeField]
    private GameObject groundCrackPrefab;

    [SerializeField]
    private GameObject hitEffectPrefab;

    [SerializeField]
    private GameObject chargeTrailPrefab;

    [SerializeField]
    private GameObject frostAura;


    // ============================================================
    // HEALTH
    // ============================================================

    [Header("Health")]

    [SerializeField]
    private float maxHealth = 1000f;

    private float currentHealth;


    // ============================================================
    // DAMAGE
    // ============================================================

    [Header("Attack Damage")]

    [SerializeField]
    private float smashDamage = 25f;

    [SerializeField]
    private float shockwaveDamage = 20f;

    [SerializeField]
    private float boulderDamage = 30f;

    [SerializeField]
    private float fallingIceDamage = 20f;

    [SerializeField]
    private float iceShardsDamage = 25f;

    [SerializeField]
    private float chargeDamage = 35f;


    // ============================================================
    // ATTACK RANGES
    // ============================================================

    [Header("Attack Ranges")]

    [SerializeField]
    private float smashRange = 3.5f;

    [SerializeField]
    private float shockwaveRange = 7f;

    [SerializeField]
    private float boulderMinRange = 4f;

    [SerializeField]
    private float boulderMaxRange = 16f;

    [SerializeField]
    private float iceRainMinRange = 6f;

    [SerializeField]
    private float iceRainMaxRange = 14f;

    [SerializeField]
    private float iceShardsRange = 6f;

    [SerializeField]
    private float chargeMinRange = 4f;

    [SerializeField]
    private float chargeMaxRange = 10f;


    // ============================================================
    // COOLDOWNS
    // ============================================================

    [Header("Cooldowns")]

    [SerializeField]
    private float smashCooldown = 3f;

    [SerializeField]
    private float shockwaveCooldown = 5f;

    [SerializeField]
    private float boulderCooldown = 6f;

    [SerializeField]
    private float iceRainCooldown = 8f;

    [SerializeField]
    private float iceShardsCooldown = 5f;

    [SerializeField]
    private float chargeCooldown = 7f;

    [SerializeField]
    private float phase3CooldownMultiplier = 0.65f;


    // ============================================================
    // TIMING
    // ============================================================

    [Header("Timing")]

    [SerializeField]
    private float decisionInterval = 0.25f;

    [SerializeField]
    private float attackRecovery = 0.25f;

    [SerializeField]
    private float hurtDuration = 0.35f;

    [SerializeField]
    private float chargeDuration = 1.2f;


    // ============================================================
    // PROJECTILE SETTINGS
    // ============================================================

    [Header("Projectile Settings")]

    [SerializeField]
    private float boulderSpeed = 7f;

    [SerializeField]
    private float boulderLifetime = 5f;

    [SerializeField]
    private float boulderScale = 2.5f;

    [SerializeField]
    private float shockwaveSpeed = 6f;

    [SerializeField]
    private float shockwaveLifetime = 2f;

    [SerializeField]
    private float shockwaveScale = 3f;

    [SerializeField]
    private float iceShardSpeed = 8f;

    [SerializeField]
    private float iceShardLifetime = 3f;

    [SerializeField]
    private float iceShardScale = 1.5f;


    // ============================================================
    // ICE RAIN SETTINGS
    // ============================================================

    [Header("Ice Rain")]

    [SerializeField]
    private int iceRainWaves = 2;

    [SerializeField]
    private int fallingIcePerWave = 4;

    [SerializeField]
    private float iceRainWaveDelay = 0.6f;

    [SerializeField]
    private float iceRainSpawnDelay = 0.18f;

    [SerializeField]
    private float iceRainHorizontalSpread = 4f;

    [SerializeField]
    private float iceRainHeight = 8f;

    [SerializeField]
    private float fallingIceLifetime = 4f;

    [SerializeField]
    private float fallingIceScale = 1.5f;


    // ============================================================
    // ANIMATION NAMES
    // ============================================================

    [Header("Animator State Names")]

    [SerializeField]
    private string idleAnimation = "Frostfang_Idle";

    [SerializeField]
    private string walkAnimation = "Frostfang_Walk";

    [SerializeField]
    private string hurtAnimation = "Frostfang_Hurt";

    [SerializeField]
    private string deathAnimation = "Frostfang_Death";

    [SerializeField]
    private string enragedIdleAnimation = "Frostfang_EnragedIdle";

    [SerializeField]
    private string smashAnimation = "Frostfang_HeavySmash";

    [SerializeField]
    private string boulderAnimation = "Frostfang_BoulderThrow";

    [SerializeField]
    private string shockwaveAnimation = "Frostfang_IceShockwave";

    [SerializeField]
    private string iceRainAnimation = "Frostfang_IcicleRain";

    [SerializeField]
    private string iceShardsAnimation = "Frostfang_IceShards";

    [SerializeField]
    private string chargeAnimation = "Frostfang_Charge";


    // ============================================================
    // INTERNAL VARIABLES
    // ============================================================

    private BossState state =
        BossState.Idle;

    private AttackType currentAttack =
        AttackType.None;

    private Transform player;

    private float decisionTimer;

    private float attackTimer;

    private float currentAttackStartTime;

    private bool attackEventReceived;

    private bool chargeStarted;

    private bool chargePlayerHit;

    private Vector2 chargeDirection;

    private GameObject activeChargeTrail;

    private int lastAttackIndex = -1;

    private readonly Dictionary<AttackType, float>
        cooldowns =
        new Dictionary<AttackType, float>();


    // ============================================================
    // AWAKE
    // ============================================================

    private void Awake()
    {
        if (animator == null)
            animator =
                GetComponentInChildren<Animator>();

        if (rb == null)
            rb =
                GetComponent<Rigidbody2D>();

        if (graphics == null &&
            animator != null)
        {
            graphics =
                animator.transform;
        }


        cooldowns[AttackType.HeavySmash] = 0f;
        cooldowns[AttackType.Shockwave] = 0f;
        cooldowns[AttackType.Boulder] = 0f;
        cooldowns[AttackType.IceRain] = 0f;
        cooldowns[AttackType.IceShards] = 0f;
        cooldowns[AttackType.Charge] = 0f;
    }


    // ============================================================
    // START
    // ============================================================

    private void Start()
    {
        currentHealth =
            maxHealth;

        if (smashHitbox != null)
            smashHitbox.enabled = false;

        if (chargeHitbox != null)
            chargeHitbox.enabled = false;

        if (frostAura != null)
            frostAura.SetActive(false);


        FindPlayer();

        PlayAnimation(
            idleAnimation
        );

        Debug.Log(
            "[FrostFang] AI started."
        );
    }


    // ============================================================
    // UPDATE
    // ============================================================

    private void Update()
    {
        if (state == BossState.Dead)
            return;


        FindPlayer();

        UpdateCooldowns();


        if (state == BossState.Hurt)
            return;

        if (state == BossState.Charging)
            return;

        if (state == BossState.Attacking)
        {
            CheckAttackSafety();
            return;
        }

        if (state == BossState.Recovering)
            return;


        if (player == null)
        {
            state =
                BossState.Idle;

            PlayIdleAnimation();

            return;
        }


        float distance =
            Vector2.Distance(
                transform.position,
                player.position
            );


        if (distance > detectionRange)
        {
            state =
                BossState.Idle;

            PlayIdleAnimation();

            return;
        }


        FacePlayer();


        decisionTimer -=
            Time.deltaTime;


        if (decisionTimer > 0f)
            return;


        decisionTimer =
            decisionInterval;


        AttackType chosenAttack =
            ChooseAttack(distance);


        if (chosenAttack != AttackType.None)
        {
            StartAttack(
                chosenAttack
            );
        }
        else
        {
            state =
                BossState.Chasing;

            PlayAnimation(
                walkAnimation
            );
        }
    }


    // ============================================================
    // FIXED UPDATE
    // ============================================================

    private void FixedUpdate()
    {
        if (state == BossState.Dead)
            return;


        if (state == BossState.Charging)
        {
            PerformChargeMovement();
            return;
        }


        if (state != BossState.Chasing)
            return;


        if (player == null)
            return;


        float distance =
            Vector2.Distance(
                transform.position,
                player.position
            );


        if (distance <= attackStopDistance)
            return;


        Vector2 direction =
            (
                (Vector2)player.position -
                rb.position
            ).normalized;


        rb.MovePosition(
            rb.position +
            direction *
            moveSpeed *
            Time.fixedDeltaTime
        );
    }


    // ============================================================
    // FIND PLAYER
    // ============================================================

    private void FindPlayer()
    {
        if (player != null)
            return;


        GameObject found =
            GameObject.FindGameObjectWithTag(
                playerTag
            );


        if (found != null)
        {
            player =
                found.transform;

            Debug.Log(
                "[FrostFang] Player found: "
                + found.name
            );
        }
    }


    // ============================================================
    // COOLDOWNS
    // ============================================================

    private void UpdateCooldowns()
    {
        List<AttackType> keys =
            new List<AttackType>(
                cooldowns.Keys
            );


        foreach (AttackType attack in keys)
        {
            if (cooldowns[attack] > 0f)
            {
                cooldowns[attack] -=
                    Time.deltaTime;
            }
        }
    }


    private float GetCooldown(
        AttackType attack)
    {
        float value =
            cooldowns[attack];


        if (GetPhase() >= 3)
            value *=
                phase3CooldownMultiplier;


        return value;
    }


    // ============================================================
    // PHASE
    // ============================================================

    private int GetPhase()
    {
        if (currentHealth <= maxHealth * 0.4f)
            return 3;

        if (currentHealth <= maxHealth * 0.7f)
            return 2;

        return 1;
    }


    // ============================================================
    // ATTACK SELECTION
    // ============================================================

    private AttackType ChooseAttack(
        float distance)
    {
        List<AttackType> valid =
            new List<AttackType>();


        // --------------------------------------------------------
        // PHASE 1
        // --------------------------------------------------------

        if (distance <= smashRange &&
            cooldowns[AttackType.HeavySmash] <= 0f)
        {
            valid.Add(
                AttackType.HeavySmash
            );
        }


        if (distance <= shockwaveRange &&
            cooldowns[AttackType.Shockwave] <= 0f)
        {
            valid.Add(
                AttackType.Shockwave
            );
        }


        if (distance >= boulderMinRange &&
            distance <= boulderMaxRange &&
            cooldowns[AttackType.Boulder] <= 0f)
        {
            valid.Add(
                AttackType.Boulder
            );
        }


        // --------------------------------------------------------
        // PHASE 2
        // --------------------------------------------------------

        int phase =
            GetPhase();


        if (phase >= 2)
        {
            if (distance >= iceRainMinRange &&
                distance <= iceRainMaxRange &&
                cooldowns[AttackType.IceRain] <= 0f)
            {
                valid.Add(
                    AttackType.IceRain
                );
            }


            if (distance >= chargeMinRange &&
                distance <= chargeMaxRange &&
                cooldowns[AttackType.Charge] <= 0f)
            {
                valid.Add(
                    AttackType.Charge
                );
            }


            // Only use Ice Shards if the
            // actual Animator state exists.
            if (distance <= iceShardsRange &&
                cooldowns[AttackType.IceShards] <= 0f &&
                HasAnimationState(
                    iceShardsAnimation))
            {
                valid.Add(
                    AttackType.IceShards
                );
            }
        }


        if (valid.Count == 0)
            return AttackType.None;


        // --------------------------------------------------------
        // AVOID SAME ATTACK REPEATING
        // --------------------------------------------------------

        if (valid.Count > 1)
        {
            valid.RemoveAll(
                attack =>
                    (int)attack ==
                    lastAttackIndex
            );
        }


        if (valid.Count == 0)
            return AttackType.None;


        AttackType selected =
            valid[
                Random.Range(
                    0,
                    valid.Count
                )
            ];


        lastAttackIndex =
            (int)selected;


        return selected;
    }


    // ============================================================
    // START ATTACK
    // ============================================================

    private void StartAttack(
        AttackType attack)
    {
        state =
            BossState.Attacking;

        currentAttack =
            attack;

        attackEventReceived =
            false;

        currentAttackStartTime =
            Time.time;


        cooldowns[attack] =
            GetAttackCooldownValue(
                attack
            );


        Debug.Log(
            "[FrostFang] Using attack: "
            + attack
        );


        switch (attack)
        {
            case AttackType.HeavySmash:

                PlayAnimation(
                    smashAnimation
                );

                break;


            case AttackType.Shockwave:

                PlayAnimation(
                    shockwaveAnimation
                );

                break;


            case AttackType.Boulder:

                PlayAnimation(
                    boulderAnimation
                );

                break;


            case AttackType.IceRain:

                PlayAnimation(
                    iceRainAnimation
                );

                break;


            case AttackType.IceShards:

                PlayAnimation(
                    iceShardsAnimation
                );

                break;


            case AttackType.Charge:

                PlayAnimation(
                    chargeAnimation
                );

                break;
        }
    }


    // ============================================================
    // ATTACK COOLDOWN VALUE
    // ============================================================

    private float GetAttackCooldownValue(
        AttackType attack)
    {
        float value = 0f;


        switch (attack)
        {
            case AttackType.HeavySmash:
                value = smashCooldown;
                break;

            case AttackType.Shockwave:
                value = shockwaveCooldown;
                break;

            case AttackType.Boulder:
                value = boulderCooldown;
                break;

            case AttackType.IceRain:
                value = iceRainCooldown;
                break;

            case AttackType.IceShards:
                value = iceShardsCooldown;
                break;

            case AttackType.Charge:
                value = chargeCooldown;
                break;
        }


        return value;
    }


    // ============================================================
    // ATTACK SAFETY
    // ============================================================

    private void CheckAttackSafety()
    {
        // Give animations enough time to finish.
        if (Time.time -
            currentAttackStartTime < 0.25f)
        {
            return;
        }


        // If an Animation Event has fired,
        // allow the animation to finish.
        if (attackEventReceived)
            return;


        // Safety timeout.
        if (Time.time -
            currentAttackStartTime > 4f)
        {
            FinishAttack();
        }
    }


    private void FinishAttack()
    {
        if (state != BossState.Attacking)
            return;


        state =
            BossState.Recovering;

        currentAttack =
            AttackType.None;


        StartCoroutine(
            RecoveryRoutine()
        );
    }


    private IEnumerator RecoveryRoutine()
    {
        yield return new WaitForSeconds(
            attackRecovery
        );


        if (state == BossState.Dead)
            yield break;


        state =
            BossState.Idle;


        PlayIdleAnimation();
    }


    // ============================================================
    // SMASH EVENT
    // ============================================================

    public void Animation_SmashImpact()
    {
        if (state != BossState.Attacking)
            return;

        if (currentAttack != AttackType.HeavySmash)
            return;


        attackEventReceived = true;


        Debug.Log(
            "[FrostFang] Smash impact!"
        );


        DealHitboxDamage(
            smashHitbox,
            smashDamage
        );


        SpawnEffect(
            groundCrackPrefab,
            smashPoint,
            2f
        );


        if (hitEffectPrefab != null &&
            smashPoint != null)
        {
            SpawnEffect(
                hitEffectPrefab,
                smashPoint,
                1f
            );
        }


        StartCoroutine(
            DisableHitboxAfter(
                smashHitbox,
                0.2f
            )
        );
    }


    // ============================================================
    // BOULDER EVENT
    // ============================================================

    public void Animation_SpawnBoulder()
    {
        if (state != BossState.Attacking)
            return;

        if (currentAttack != AttackType.Boulder)
            return;


        attackEventReceived = true;


        if (boulderPrefab == null)
        {
            Debug.LogError(
                "[FrostFang] Boulder Prefab is NOT assigned!"
            );

            FinishAttack();

            return;
        }


        Vector3 spawnPosition =
            boulderPoint != null
                ? boulderPoint.position
                : transform.position;


        Vector2 direction;


        if (player != null)
        {
            direction =
                (
                    (Vector2)player.position -
                    (Vector2)spawnPosition
                ).normalized;
        }
        else
        {
            direction =
                FacingDirection();
        }


        GameObject boulder =
            Instantiate(
                boulderPrefab,
                spawnPosition,
                Quaternion.identity
            );


        boulder.transform.localScale *=
            boulderScale;


        FrostFangProjectile projectile =
            boulder.GetComponent<FrostFangProjectile>();


        if (projectile == null)
        {
            Debug.LogError(
                "[FrostFang] Boulder prefab "
                + "does not have FrostFangProjectile!"
            );

            Destroy(boulder);

            FinishAttack();

            return;
        }


        projectile.InitializeStraight(
            direction,
            boulderSpeed,
            boulderDamage,
            playerTag,
            boulderLifetime,
            transform
        );


        Debug.Log(
            "[FrostFang] Ice Boulder spawned."
        );


        StartCoroutine(
            FinishAfterDelay(
                0.2f
            )
        );
    }


    // ============================================================
    // SHOCKWAVE EVENT
    // ============================================================

    public void Animation_SpawnShockwave()
    {
        if (state != BossState.Attacking)
            return;

        if (currentAttack != AttackType.Shockwave)
            return;


        attackEventReceived = true;


        Debug.Log(
            "[FrostFang] SHOCKWAVE EVENT FIRED!"
        );


        if (shockwavePrefab == null)
        {
            Debug.LogError(
                "[FrostFang] Shockwave Prefab is NOT assigned!"
            );

            FinishAttack();

            return;
        }


        Vector3 spawnPosition =
            shockwavePoint != null
                ? shockwavePoint.position
                : transform.position;


        // --------------------------------------------------------
        // IMPORTANT
        // Shockwave only cares about the player's X position.
        // It does NOT chase vertically.
        // --------------------------------------------------------

        Vector2 direction;


        if (player != null)
        {
            float difference =
                player.position.x -
                spawnPosition.x;


            direction =
                difference >= 0f
                    ? Vector2.right
                    : Vector2.left;
        }
        else
        {
            direction =
                FacingDirection();
        }


        GameObject shockwave =
            Instantiate(
                shockwavePrefab,
                spawnPosition,
                Quaternion.identity
            );


        shockwave.transform.localScale *=
            shockwaveScale;


        FrostFangProjectile projectile =
            shockwave.GetComponent<FrostFangProjectile>();


        if (projectile == null)
        {
            Debug.LogError(
                "[FrostFang] Shockwave prefab "
                + "does not have FrostFangProjectile!"
            );

            Destroy(shockwave);

            FinishAttack();

            return;
        }


        projectile.InitializeGroundWave(
            direction,
            shockwaveSpeed,
            shockwaveDamage,
            playerTag,
            shockwaveLifetime,
            transform
        );


        Debug.Log(
            "[FrostFang] Ground Shockwave spawned."
        );


        StartCoroutine(
            FinishAfterDelay(
                0.2f
            )
        );
    }


    // ============================================================
    // ICE RAIN EVENT
    // ============================================================

    public void Animation_StartIceRain()
    {
        if (state != BossState.Attacking)
            return;

        if (currentAttack != AttackType.IceRain)
            return;


        attackEventReceived = true;


        StartCoroutine(
            IceRainRoutine()
        );
    }


    private IEnumerator IceRainRoutine()
    {
        if (player == null)
        {
            FinishAttack();
            yield break;
        }


        Vector2 targetPosition =
            player.position;


        // Visual rain effect.
        if (iceRainPrefab != null)
        {
            GameObject rain =
                Instantiate(
                    iceRainPrefab,
                    targetPosition,
                    Quaternion.identity
                );

            Destroy(
                rain,
                3f
            );
        }


        for (
            int wave = 0;
            wave < iceRainWaves;
            wave++
        )
        {
            for (
                int i = 0;
                i < fallingIcePerWave;
                i++
            )
            {
                SpawnFallingIce(
                    targetPosition
                );


                yield return new WaitForSeconds(
                    iceRainSpawnDelay
                );
            }


            if (wave <
                iceRainWaves - 1)
            {
                yield return new WaitForSeconds(
                    iceRainWaveDelay
                );
            }
        }


        FinishAttack();
    }


    private void SpawnFallingIce(
        Vector2 targetPosition)
    {
        if (fallingIcePrefab == null)
            return;


        float randomX =
            Random.Range(
                -iceRainHorizontalSpread,
                iceRainHorizontalSpread
            );


        Vector3 spawnPosition =
            new Vector3(
                targetPosition.x +
                randomX,

                targetPosition.y +
                iceRainHeight,

                0f
            );


        GameObject ice =
            Instantiate(
                fallingIcePrefab,
                spawnPosition,
                Quaternion.identity
            );


        ice.transform.localScale *=
            fallingIceScale;


        FrostFangProjectile projectile =
            ice.GetComponent<FrostFangProjectile>();


        if (projectile != null)
        {
            projectile.InitializeFalling(
                fallingIceDamage,
                playerTag,
                fallingIceLifetime,
                transform
            );
        }
    }


    // ============================================================
    // ICE SHARDS EVENT
    // ============================================================

    public void Animation_SpawnIceShards()
    {
        if (state != BossState.Attacking)
            return;

        if (currentAttack != AttackType.IceShards)
            return;


        attackEventReceived = true;


        if (iceShardsPrefab == null)
        {
            Debug.LogError(
                "[FrostFang] Ice Shards Prefab "
                + "is NOT assigned!"
            );

            FinishAttack();

            return;
        }


        Vector3 spawnPosition =
            boulderPoint != null
                ? boulderPoint.position
                : transform.position;


        Vector2 direction =
            player != null
                ? (
                    (Vector2)player.position -
                    (Vector2)spawnPosition
                ).normalized
                : FacingDirection();


        GameObject shards =
            Instantiate(
                iceShardsPrefab,
                spawnPosition,
                Quaternion.identity
            );


        shards.transform.localScale *=
            iceShardScale;


        FrostFangProjectile projectile =
            shards.GetComponent<FrostFangProjectile>();


        if (projectile != null)
        {
            projectile.InitializeStraight(
                direction,
                iceShardSpeed,
                iceShardsDamage,
                playerTag,
                iceShardLifetime,
                transform
            );
        }


        StartCoroutine(
            FinishAfterDelay(
                0.2f
            )
        );
    }


    // ============================================================
    // CHARGE START
    // ============================================================

    public void Animation_StartCharge()
    {
        if (state != BossState.Attacking)
            return;

        if (currentAttack != AttackType.Charge)
            return;


        attackEventReceived = true;


        if (player != null)
        {
            Vector2 direction =
                (
                    (Vector2)player.position -
                    (Vector2)transform.position
                ).normalized;


            chargeDirection =
                new Vector2(
                    Mathf.Sign(direction.x),
                    0f
                );
        }
        else
        {
            chargeDirection =
                FacingDirection();
        }


        if (chargeDirection.x == 0f)
            chargeDirection =
                Vector2.right;


        chargeStarted = true;
        chargePlayerHit = false;

        state =
            BossState.Charging;


        if (chargeHitbox != null)
            chargeHitbox.enabled = true;


        if (chargeTrailPrefab != null)
        {
            activeChargeTrail =
                Instantiate(
                    chargeTrailPrefab,
                    transform.position,
                    Quaternion.identity,
                    transform
                );
        }


        Debug.Log(
            "[FrostFang] Charge started."
        );


        StartCoroutine(
            ChargeSafetyRoutine()
        );
    }


    // ============================================================
    // CHARGE MOVEMENT
    // ============================================================

    private void PerformChargeMovement()
    {
        if (!chargeStarted)
            return;


        Vector2 movement =
            chargeDirection *
            8f *
            Time.fixedDeltaTime;


        rb.MovePosition(
            rb.position +
            movement
        );


        if (!chargePlayerHit &&
            chargeHitbox != null)
        {
            DealHitboxDamage(
                chargeHitbox,
                chargeDamage,
                true
            );
        }
    }


    // ============================================================
    // CHARGE END
    // ============================================================

    public void Animation_EndCharge()
    {
        if (state != BossState.Charging)
            return;


        EndCharge();
    }


    private void EndCharge()
    {
        chargeStarted = false;


        if (chargeHitbox != null)
            chargeHitbox.enabled = false;


        if (activeChargeTrail != null)
        {
            Destroy(
                activeChargeTrail
            );

            activeChargeTrail =
                null;
        }


        state =
            BossState.Recovering;

        currentAttack =
            AttackType.None;


        StartCoroutine(
            RecoveryRoutine()
        );


        Debug.Log(
            "[FrostFang] Charge ended."
        );
    }


    private IEnumerator ChargeSafetyRoutine()
    {
        yield return new WaitForSeconds(
            chargeDuration
        );


        if (state ==
            BossState.Charging)
        {
            EndCharge();
        }
    }


    // ============================================================
    // HITBOX DAMAGE
    // ============================================================

    private void DealHitboxDamage(
        Collider2D hitbox,
        float damage,
        bool singleHit = false)
    {
        if (hitbox == null)
            return;


        ContactFilter2D filter =
            new ContactFilter2D();

        filter.NoFilter();
        filter.useTriggers = true;


        List<Collider2D> results =
            new List<Collider2D>();


        int count =
            hitbox.Overlap(
                filter,
                results
            );


        for (
            int i = 0;
            i < count;
            i++)
        {
            Collider2D other =
                results[i];


            if (other == null)
                continue;


            Transform root =
                other.transform.root;


            if (!root.CompareTag(playerTag))
                continue;


            root.SendMessageUpwards(
                "TakeDamage",
                damage,
                SendMessageOptions.DontRequireReceiver
            );


            if (singleHit)
            {
                chargePlayerHit =
                    true;

                break;
            }
        }
    }


    // ============================================================
    // DISABLE HITBOX
    // ============================================================

    private IEnumerator DisableHitboxAfter(
        Collider2D hitbox,
        float duration)
    {
        if (hitbox != null)
            hitbox.enabled = true;


        yield return new WaitForSeconds(
            duration
        );


        if (hitbox != null)
            hitbox.enabled = false;


        FinishAttack();
    }


    // ============================================================
    // EFFECT
    // ============================================================

    private void SpawnEffect(
        GameObject prefab,
        Transform point,
        float lifetime)
    {
        if (prefab == null)
            return;


        Vector3 position =
            point != null
                ? point.position
                : transform.position;


        GameObject effect =
            Instantiate(
                prefab,
                position,
                Quaternion.identity
            );


        Destroy(
            effect,
            lifetime
        );
    }


    // ============================================================
    // FACE PLAYER
    // ============================================================

    private void FacePlayer()
    {
        if (player == null)
            return;


        float difference =
            player.position.x -
            transform.position.x;


        if (Mathf.Abs(difference) <
            0.05f)
        {
            return;
        }


        float sign =
            Mathf.Sign(difference);


        if (graphics != null)
        {
            Vector3 scale =
                graphics.localScale;

            scale.x =
                Mathf.Abs(scale.x) *
                sign;

            graphics.localScale =
                scale;
        }
    }


    // ============================================================
    // FACING DIRECTION
    // ============================================================

    private Vector2 FacingDirection()
    {
        if (graphics != null)
        {
            return graphics.localScale.x >= 0f
                ? Vector2.right
                : Vector2.left;
        }


        return Vector2.right;
    }


    // ============================================================
    // ANIMATION
    // ============================================================

    private void PlayIdleAnimation()
    {
        if (GetPhase() >= 3)
        {
            PlayAnimation(
                enragedIdleAnimation
            );
        }
        else
        {
            PlayAnimation(
                idleAnimation
            );
        }
    }


    private bool HasAnimationState(
        string stateName)
    {
        if (animator == null)
            return false;


        if (string.IsNullOrEmpty(
            stateName))
        {
            return false;
        }


        int hash =
            Animator.StringToHash(
                stateName
            );


        return animator.HasState(
            0,
            hash
        );
    }


    private void PlayAnimation(
    string animationName)
    {
        if (animator == null)
        {
            Debug.LogError(
                "[FrostFang] Animator is missing!"
            );

            return;
        }


        if (!HasAnimationState(animationName))
        {
            Debug.LogError(
                "[FrostFang] Could not find Animator state: "
                + animationName
            );

            return;
        }


        AnimatorStateInfo currentState =
            animator.GetCurrentAnimatorStateInfo(0);


        // --------------------------------------------------------
        // IMPORTANT:
        // Do NOT restart the animation if it is already playing.
        // --------------------------------------------------------

        if (currentState.IsName(animationName))
        {
            return;
        }


        animator.Play(
            animationName,
            0,
            0f
        );
    }


    // ============================================================
    // ATTACK FINISH DELAY
    // ============================================================

    private IEnumerator FinishAfterDelay(
        float delay)
    {
        yield return new WaitForSeconds(
            delay
        );


        FinishAttack();
    }


    // ============================================================
    // TAKE DAMAGE
    // ============================================================

    public void TakeDamage(
        float damage)
    {
        if (state == BossState.Dead)
            return;


        currentHealth -=
            damage;


        currentHealth =
            Mathf.Max(
                currentHealth,
                0f
            );


        Debug.Log(
            "[FrostFang] Took "
            + damage
            + " damage. HP: "
            + currentHealth
            + "/"
            + maxHealth
        );


        if (hitEffectPrefab != null)
        {
            SpawnEffect(
                hitEffectPrefab,
                null,
                1f
            );
        }


        if (currentHealth <= 0f)
        {
            Die();
            return;
        }


        UpdatePhaseEffects();


        StopAllCoroutines();


        if (smashHitbox != null)
            smashHitbox.enabled = false;

        if (chargeHitbox != null)
            chargeHitbox.enabled = false;


        state =
            BossState.Hurt;


        PlayAnimation(
            hurtAnimation
        );


        StartCoroutine(
            HurtRoutine()
        );
    }


    public void TakeDamage(
        int damage)
    {
        TakeDamage(
            (float)damage
        );
    }


    // ============================================================
    // HURT
    // ============================================================

    private IEnumerator HurtRoutine()
    {
        yield return new WaitForSeconds(
            hurtDuration
        );


        if (state == BossState.Dead)
            yield break;


        state =
            BossState.Recovering;


        yield return new WaitForSeconds(
            attackRecovery
        );


        state =
            BossState.Idle;


        PlayIdleAnimation();
    }


    // ============================================================
    // PHASE EFFECTS
    // ============================================================

    private void UpdatePhaseEffects()
    {
        int phase =
            GetPhase();


        if (frostAura != null)
        {
            frostAura.SetActive(
                phase >= 3
            );
        }


        if (phase >= 3)
        {
            Debug.Log(
                "[FrostFang] PHASE 3 - ENRAGED!"
            );
        }
    }


    // ============================================================
    // DEATH
    // ============================================================

    private void Die()
    {
        state =
            BossState.Dead;


        StopAllCoroutines();


        if (smashHitbox != null)
            smashHitbox.enabled = false;

        if (chargeHitbox != null)
            chargeHitbox.enabled = false;


        if (frostAura != null)
            frostAura.SetActive(false);


        if (activeChargeTrail != null)
        {
            Destroy(
                activeChargeTrail
            );

            activeChargeTrail =
                null;
        }


        if (rb != null)
        {
            rb.linearVelocity =
                Vector2.zero;
        }


        PlayAnimation(
            deathAnimation
        );


        Debug.Log(
            "[FrostFang] DEFEATED!"
        );
    }


    // ============================================================
    // GIZMOS
    // ============================================================

    private void OnDrawGizmosSelected()
    {
        if (detectionPoint != null)
        {
            Gizmos.DrawWireSphere(
                detectionPoint.position,
                detectionRange
            );
        }


        if (smashPoint != null)
        {
            Gizmos.DrawWireSphere(
                smashPoint.position,
                smashRange
            );
        }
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