using System.Collections.Generic;
using UnityEngine;

// =============================================================
// TORNADO WIND  (the flying part of the Tornado Strike)
//
// Created by PlayerSpecialAttack. It:
//   - flies forward, looping the wind animation
//   - damages EVERY enemy it passes through (each one only once)
//   - stops and fades away when it hits a wall or has flown far enough
//   - plays the "dissipate" animation, then removes itself
// =============================================================

public class TornadoWind : MonoBehaviour
{
    private SpriteRenderer sprite;

    private Sprite[] flightFrames;
    private Sprite[] dissipateFrames;

    private Vector2 direction;
    private float speed;
    private float maxDistance;
    private float flightFrameTime;
    private float dissipateFrameTime;
    private int damage;
    private LayerMask enemyMask;
    private float scale;

    private float travelled;
    private float animTimer;
    private int frame;
    private bool dissipating;

    private Vector2 boxSize;
    private float frontOffset;

    private readonly HashSet<Component> alreadyHit = new HashSet<Component>();

    public bool IsDissipating { get { return dissipating; } }
    public int EnemiesHit { get { return alreadyHit.Count; } }

    public void Launch(
        TornadoStrikeData data,
        Vector2 flyDirection,
        float worldScale,
        LayerMask enemies)
    {
        flightFrames = data.windFlight;
        dissipateFrames = data.dissipate;

        direction = flyDirection.x < 0f ? Vector2.left : Vector2.right;
        speed = data.windSpeed;
        maxDistance = data.windDistance;
        flightFrameTime = 1f / Mathf.Max(1f, data.windFps);
        dissipateFrameTime = data.dissipateFrameTime;
        damage = data.damage;
        enemyMask = enemies;
        scale = worldScale * data.windScale;

        sprite = GetComponent<SpriteRenderer>();

        if (sprite == null)
            sprite = gameObject.AddComponent<SpriteRenderer>();

        sprite.sortingOrder = 5;
        sprite.flipX = direction.x < 0f;

        transform.localScale = new Vector3(scale, scale, 1f);

        if (flightFrames != null && flightFrames.Length > 0)
        {
            sprite.sprite = flightFrames[0];

            // the hit area follows the size of the drawn crescent
            Vector3 size = flightFrames[0].bounds.size;
            boxSize = new Vector2(size.x * scale * 0.75f, size.y * scale * 0.9f);
            frontOffset = size.x * scale * 0.47f;   // the leading edge of the crescent
        }
    }

    private void Update()
    {
        if (sprite == null)
            return;

        if (dissipating)
        {
            AnimateDissipate();
            return;
        }

        Fly();
        AnimateFlight();
        HitEnemies();
        CheckWall();

        if (travelled >= maxDistance)
            BeginDissipate();
    }

    // ---------------------------------------------------------
    // FLYING
    // ---------------------------------------------------------

    private void Fly()
    {
        float step = speed * Time.deltaTime;

        transform.position += (Vector3)(direction * step);

        travelled += step;
    }

    private void AnimateFlight()
    {
        if (flightFrames == null || flightFrames.Length == 0)
            return;

        animTimer += Time.deltaTime;

        while (animTimer >= flightFrameTime)
        {
            animTimer -= flightFrameTime;
            frame = (frame + 1) % flightFrames.Length;
        }

        sprite.sprite = flightFrames[frame];
    }

    // ---------------------------------------------------------
    // DAMAGE
    // ---------------------------------------------------------

    private void HitEnemies()
    {
        Collider2D[] found = Physics2D.OverlapBoxAll(transform.position, boxSize, 0f, enemyMask);

        for (int i = 0; i < found.Length; i++)
        {
            Collider2D col = found[i];

            if (col == null)
                continue;

            if (EnemyDamage.IsIgnoredTrigger(col))
                continue;

            EnemyDamage.TryDamage(col, damage, direction, alreadyHit, "TORNADO STRIKE");
        }
    }

    // ---------------------------------------------------------
    // WALLS
    // ---------------------------------------------------------

    private void CheckWall()
    {
        Vector2 front = (Vector2)transform.position + direction * frontOffset;

        Collider2D[] touching = Physics2D.OverlapCircleAll(front, 0.2f);

        for (int i = 0; i < touching.Length; i++)
        {
            Collider2D c = touching[i];

            if (c == null || c.isTrigger)
                continue;

            // enemies and the player never stop the wind - solid terrain does
            if (c.CompareTag("Enemy") || c.CompareTag("Player"))
                continue;

            if (c.gameObject.layer == LayerMask.NameToLayer("Enemy"))
                continue;

            BeginDissipate();
            return;
        }
    }

    // ---------------------------------------------------------
    // FADING AWAY
    // ---------------------------------------------------------

    private void BeginDissipate()
    {
        if (dissipating)
            return;

        dissipating = true;
        frame = 0;
        animTimer = 0f;

        if (dissipateFrames == null || dissipateFrames.Length == 0)
        {
            Destroy(gameObject);
            return;
        }

        sprite.sprite = dissipateFrames[0];
    }

    private void AnimateDissipate()
    {
        animTimer += Time.deltaTime;

        while (animTimer >= dissipateFrameTime)
        {
            animTimer -= dissipateFrameTime;
            frame++;

            if (frame >= dissipateFrames.Length)
            {
                Destroy(gameObject);
                return;
            }

            sprite.sprite = dissipateFrames[frame];
        }
    }
}
