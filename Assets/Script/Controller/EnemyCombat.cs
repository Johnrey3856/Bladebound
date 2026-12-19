// =============================================================
// ENEMY COMBAT SETTINGS  (one switch for every enemy)
//
// StaggerWhenHit = false  ->  enemies FIGHT BACK while you hit them.
//   A hit still hurts them (damage, red flash, health bar) but it never
//   stops them from moving, never cancels the attack they are doing and
//   never stops them starting the next one.
//
// StaggerWhenHit = true   ->  the old behaviour: a hit makes the enemy
//   flinch (hurt animation) and, for some enemies, freeze or cancel its
//   attack for a moment.
//
// Change the value below and save to switch the whole game.
// =============================================================

public static class EnemyCombat
{
    public static bool StaggerWhenHit = false;
}
