using System.Collections.Generic;
using UnityEngine;

// =============================================================
// ENEMY DAMAGE  (shared by the sword slash and the special attack)
//
// Knows how to hurt every enemy type in the game. If you add a new
// kind of enemy, add it HERE once and every player attack can hit it.
// =============================================================

public static class EnemyDamage
{
    // Enemies often carry extra trigger colliders (detection circles, attack
    // hitboxes). Those must not count as the enemy's body, otherwise an attack
    // could hit a boss from across the room. If the enemy has a solid
    // collider, its triggers are ignored.
    public static bool IsIgnoredTrigger(Collider2D col)
    {
        if (!col.isTrigger)
            return false;

        Rigidbody2D body = col.attachedRigidbody;

        if (body == null)
            return false;

        Collider2D[] attached = new Collider2D[body.attachedColliderCount];
        body.GetAttachedColliders(attached);

        for (int i = 0; i < attached.Length; i++)
        {
            if (attached[i] != null && !attached[i].isTrigger)
                return true;
        }

        return false;
    }

    // Damages the enemy that owns this collider (the Berserker mode hits harder and collects the kill energy).
    public static bool TryDamage(
        Collider2D col,
        int damage,
        Vector2 hitDirection,
        HashSet<Component> alreadyHit,
        string source)
    {
        int boosted = BerserkerMode.Boost(damage);
        bool known = TryDamageCore(col, boosted, hitDirection, alreadyHit, source);

        if (known)
            BerserkerMode.NoteHit(col);

        return known;
    }

    // Damages the enemy that owns this collider.
    // Returns true if it IS a known enemy (even if it was already hit before,
    // so "alreadyHit" makes sure each enemy is damaged only once per attack).
    private static bool TryDamageCore(
        Collider2D col,
        int damage,
        Vector2 hitDirection,
        HashSet<Component> alreadyHit,
        string source)
    {
        SlimeHealth slime = col.GetComponentInParent<SlimeHealth>();
        if (slime != null)
        {
            if (alreadyHit.Add(slime))
            {
                slime.TakeDamage(damage);
                Log(source, "SLIME", damage);
            }
            return true;
        }

        SkeletonHealth skeleton = col.GetComponentInParent<SkeletonHealth>();
        if (skeleton != null)
        {
            if (alreadyHit.Add(skeleton))
            {
                skeleton.TakeDamage(damage);
                Log(source, "SKELETON", damage);
            }
            return true;
        }

        GhostHealth ghost = col.GetComponentInParent<GhostHealth>();
        if (ghost != null)
        {
            if (alreadyHit.Add(ghost))
            {
                ghost.TakeDamage(damage);
                Log(source, "GHOST", damage);
            }
            return true;
        }

        SpiderHealth spider = col.GetComponentInParent<SpiderHealth>();
        if (spider != null)
        {
            if (alreadyHit.Add(spider))
            {
                spider.TakeDamage(damage, hitDirection);
                Log(source, "SPIDER", damage);
            }
            return true;
        }

        GoblinHealth goblin = col.GetComponentInParent<GoblinHealth>();
        if (goblin != null)
        {
            if (alreadyHit.Add(goblin))
            {
                goblin.TakeDamage(damage, hitDirection);
                Log(source, "GOBLIN", damage);
            }
            return true;
        }

        VineStranglerAI strangler = col.GetComponentInParent<VineStranglerAI>();
        if (strangler != null)
        {
            if (alreadyHit.Add(strangler))
            {
                strangler.TakeDamage((float)damage);
                Log(source, "VINE STRANGLER", damage);
            }
            return true;
        }

        ToxicToadAI toad = col.GetComponentInParent<ToxicToadAI>();
        if (toad != null)
        {
            if (alreadyHit.Add(toad))
            {
                toad.TakeDamage((float)damage);
                Log(source, "TOXIC TOAD", damage);
            }
            return true;
        }

        ScarabBruteAI brute = col.GetComponentInParent<ScarabBruteAI>();
        if (brute != null)
        {
            if (alreadyHit.Add(brute))
            {
                brute.TakeDamage((float)damage);
                Log(source, "SCARAB BRUTE", damage);
            }
            return true;
        }

        SandWraithAI wraith = col.GetComponentInParent<SandWraithAI>();
        if (wraith != null)
        {
            if (alreadyHit.Add(wraith))
            {
                wraith.TakeDamage((float)damage);
                Log(source, "SAND WRAITH", damage);
            }
            return true;
        }

        FrostWolfAI wolf = col.GetComponentInParent<FrostWolfAI>();
        if (wolf != null)
        {
            if (alreadyHit.Add(wolf))
            {
                wolf.TakeDamage(damage);
                Log(source, "FROST WOLF", damage);
            }
            return true;
        }

        FrostWitchAI witch = col.GetComponentInParent<FrostWitchAI>();
        if (witch != null)
        {
            if (alreadyHit.Add(witch))
            {
                witch.TakeDamage(damage);
                Log(source, "FROST WITCH", damage);
            }
            return true;
        }

        FrostFangAI fang = col.GetComponentInParent<FrostFangAI>();
        if (fang != null)
        {
            if (alreadyHit.Add(fang))
            {
                fang.TakeDamage((float)damage);
                Log(source, "FROST FANG", damage);
            }
            return true;
        }

        SkyEnemyAI skyEnemy = col.GetComponentInParent<SkyEnemyAI>();
        if (skyEnemy != null)
        {
            if (alreadyHit.Add(skyEnemy))
            {
                skyEnemy.TakeDamage((float)damage);
                Log(source, "SKY ENEMY", damage);
            }
            return true;
        }

        GraveEnemyAI graveEnemy = col.GetComponentInParent<GraveEnemyAI>();
        if (graveEnemy != null)
        {
            if (alreadyHit.Add(graveEnemy))
            {
                graveEnemy.TakeDamage((float)damage);
                Log(source, "GRAVE ENEMY", damage);
            }
            return true;
        }

        CyberEnemyAI cyber = col.GetComponentInParent<CyberEnemyAI>();
        if (cyber != null)
        {
            if (alreadyHit.Add(cyber))
            {
                cyber.TakeDamage((float)damage);
                Log(source, "CYBER " + cyber.kind.ToString().ToUpper(), damage);
            }
            return true;
        }

        CyberOverlordAI overlord = col.GetComponentInParent<CyberOverlordAI>();
        if (overlord != null)
        {
            if (alreadyHit.Add(overlord))
            {
                overlord.TakeDamage((float)damage);
                Log(source, "CYBER OVERLORD", damage);
            }
            return true;
        }

        MushroomEnemyAI mushroom = col.GetComponentInParent<MushroomEnemyAI>();
        if (mushroom != null)
        {
            if (alreadyHit.Add(mushroom))
            {
                mushroom.TakeDamage((float)damage);
                Log(source, "MUSHROOM " + mushroom.kind.ToString().ToUpper(), damage);
            }
            return true;
        }

        IgnivarAI ignivar = col.GetComponentInParent<IgnivarAI>();
        if (ignivar != null)
        {
            if (alreadyHit.Add(ignivar))
            {
                ignivar.TakeDamage((float)damage);
                Log(source, "IGNIVAR", damage);
            }
            return true;
        }

        return false;
    }

    private static void Log(string source, string enemy, int damage)
    {
        Debug.Log(source + " HIT " + enemy + " FOR " + damage + " DAMAGE!");
    }
}
