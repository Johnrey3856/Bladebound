using System.Collections.Generic;
using UnityEngine;

// =============================================================
// ENEMY FREEZE
//
// When the warrior dies every living enemy stops fighting:
// its AI is switched off, whatever attack it was in the middle
// of is cancelled, it stops moving and goes back to its idle pose.
// Called once by PlayerHealth when the warrior dies.
// =============================================================

public static class EnemyFreeze
{
    private static readonly string[] IdleStates =
    {
        "Idle", "idle", "IDLE", "Idle_0", "sk_Idle", "hp_Idle", "gf_Idle", "gk_Idle", "cm_Idle", "sl_Idle", "jw_Idle", "tg_Idle", "bc_Idle", "lt_Idle", "ls_Idle", "Ignivar_Idle"
    };

    public static void StopAll()
    {
        int enemyLayer = LayerMask.NameToLayer("Enemy");
        HashSet<GameObject> done = new HashSet<GameObject>();

        foreach (Rigidbody2D rb in Object.FindObjectsByType<Rigidbody2D>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            TryFreeze(rb.gameObject, enemyLayer, done);

        foreach (Collider2D c in Object.FindObjectsByType<Collider2D>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            TryFreeze(c.attachedRigidbody != null ? c.attachedRigidbody.gameObject : c.gameObject, enemyLayer, done);
    }

    private static void TryFreeze(GameObject go, int enemyLayer, HashSet<GameObject> done)
    {
        // the enemy is the root object that carries the Enemy tag / layer
        Transform t = go.transform;

        while (t != null && !(t.CompareTag("Enemy") || (enemyLayer >= 0 && t.gameObject.layer == enemyLayer)))
            t = t.parent;

        if (t == null)
            return;

        GameObject enemy = t.gameObject;

        if (!done.Add(enemy))
            return;

        // bodies of dead enemies are not enemies any more (EnemyCorpse changes tag and layer)
        if (enemy.GetComponent<EnemyCorpse>() != null)
            return;

        Freeze(enemy);
    }

    private static void Freeze(GameObject enemy)
    {
        foreach (MonoBehaviour mb in enemy.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (mb == null)
                continue;

            // keep the health bar; everything else (AI, attack scripts) stops
            if (mb is EnemyHealthBar || mb is EnemyCorpse)
                continue;

            mb.StopAllCoroutines();
            mb.enabled = false;
        }

        // attack boxes off
        foreach (Collider2D c in enemy.GetComponentsInChildren<Collider2D>(true))
        {
            if (c != null && c.isTrigger)
                c.enabled = false;
        }

        Rigidbody2D rb = enemy.GetComponent<Rigidbody2D>();

        if (rb != null)
        {
            Vector2 v = rb.linearVelocity;
            rb.linearVelocity = rb.gravityScale == 0f ? Vector2.zero : new Vector2(0f, v.y);
        }

        // back to the idle pose
        foreach (Animator an in enemy.GetComponentsInChildren<Animator>(true))
        {
            if (an == null || an.runtimeAnimatorController == null)
                continue;

            foreach (string state in IdleStates)
            {
                if (an.HasState(0, Animator.StringToHash(state)))
                {
                    an.Play(state, 0, 0f);
                    break;
                }
            }
        }
    }
}
