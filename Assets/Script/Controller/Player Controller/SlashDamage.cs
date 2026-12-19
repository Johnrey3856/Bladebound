using System.Collections.Generic;
using UnityEngine;

public class SlashDamage : MonoBehaviour
{
    [Header("Damage per attack")]
    [Tooltip("Left click - first slash")]
    public int attack1Damage = 10;

    [Tooltip("Left click again - combo finisher")]
    public int attack2Damage = 15;

    [Tooltip("Right click - heavy attack")]
    public int attack3Damage = 25;

    // Damage of the swing currently being resolved (set in DealDamage)
    [System.NonSerialized] public int damage = 10;

    [Header("Attack Range")]
    public float attackRange = 1.5f;

    [Header("Enemy Detection")]
    public LayerMask enemyLayer;

    private Transform player;
    private SpriteRenderer playerSprite;

    // Remembers which enemies this swing already hit, so an enemy with
    // several colliders (body, hitbox, etc.) only takes damage ONCE per swing.
    private readonly HashSet<Component> hitThisSwing = new HashSet<Component>();

    private void Awake()
    {
        player = transform.root;

        if (player != null)
            playerSprite = player.GetComponent<SpriteRenderer>();
    }

    // =========================================================
    // DEAL DAMAGE
    // =========================================================

    public void DealDamage(int attackNumber = 1)
    {
        damage = attackNumber == 3 ? attack3Damage
               : attackNumber == 2 ? attack2Damage
               : attack1Damage;

        if (player == null)
        {
            Debug.LogWarning("Player not found!");
            return;
        }

        float direction = GetFacingDirection();

        Vector2 center = (Vector2)player.position +
                         new Vector2(direction * attackRange, 0f);

        Collider2D[] found =
            Physics2D.OverlapCircleAll(center, attackRange, enemyLayer);

        if (found.Length == 0)
        {
            Debug.Log("SLASH MISSED");
            return;
        }

        hitThisSwing.Clear();

        foreach (Collider2D col in found)
        {
            if (col == null)
                continue;

            // Skip detection circles / attack hitboxes - only real bodies get hit.
            if (EnemyDamage.IsIgnoredTrigger(col))
                continue;

            bool recognized = TryDamage(col, direction);

            if (!recognized)
            {
                Debug.LogWarning(
                    "Enemy detected, but no compatible health script " +
                    "was found on: " + col.gameObject.name
                );
            }
        }
    }

    // =========================================================
    // FIND THE RIGHT HEALTH SCRIPT AND DAMAGE IT
    // Returns true if the collider belongs to a known enemy
    // (even if it was already hit earlier in this same swing).
    // =========================================================

    private bool TryDamage(Collider2D col, float direction)
    {
        // the per-enemy-type damage code now lives in EnemyDamage (shared with the special attack)
        return EnemyDamage.TryDamage(col, damage, new Vector2(direction, 0f), hitThisSwing, "PLAYER");
    }

    private float GetFacingDirection()
    {
        if (playerSprite != null && playerSprite.flipX)
            return -1f;

        return 1f;
    }

    // =========================================================
    // ATTACK HITBOX VISUAL
    // =========================================================

    private void OnDrawGizmosSelected()
    {
        if (transform.root == null)
            return;

        Gizmos.color = Color.red;

        Vector3 center = transform.root.position;

        SpriteRenderer sprite = transform.root.GetComponent<SpriteRenderer>();

        float direction = (sprite != null && sprite.flipX) ? -1f : 1f;

        center += new Vector3(direction * attackRange, 0f, 0f);

        Gizmos.DrawWireSphere(center, attackRange);
    }
}