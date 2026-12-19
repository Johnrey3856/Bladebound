using UnityEngine;

/// <summary>
/// One playable hero. Each hero lives in its own folder with its own sprites, animator controller
/// and this profile, so characters never share animation assets.
/// The Warrior is the scene default and has no profile; every other hero is a profile in Resources/Heroes.
/// </summary>
[CreateAssetMenu(menuName = "Bladebound/Hero Profile")]
public class HeroProfile : ScriptableObject
{
    public string heroId = "Spearman";
    public string displayName = "Spearman";
    public RuntimeAnimatorController controller;
    public Sprite startSprite;

    [Header("Own skills (leave empty to keep the Warrior skills)")]
    public bool ownSkillSet = false;
    public HeroSkillDef[] skills;
    public Sprite[] guardRaise;
    public Sprite[] guardHold;
    public Sprite[] guardBlock;
    public Sprite[] guardRecover;

    [Header("Own health bar (optional)")]
    public Sprite barFrame;
    public Sprite barFillCyan, barFillYellow, barFillOrange, barFillRed;

    [Header("Combat feel")]
    public float reachMultiplier = 1f;
    public float damageMultiplier = 1f;

    private void ApplySkills(PlayerController pc)
    {
        // the Warrior's Berserker Mode and Tornado Strike do not belong to this hero
        BerserkerMode bm = pc.GetComponent<BerserkerMode>();
        if (bm != null) bm.enabled = false;
        PlayerSpecialAttack sp = pc.GetComponent<PlayerSpecialAttack>();
        if (sp != null) sp.enabled = false;

        PlayerGuard g = pc.GetComponent<PlayerGuard>();
        if (g != null)
        {
            if (guardRaise != null && guardRaise.Length > 0) g.raise = guardRaise;
            if (guardHold != null && guardHold.Length > 0) g.hold = guardHold;
            if (guardBlock != null && guardBlock.Length > 0) g.block = guardBlock;
            if (guardRecover != null && guardRecover.Length > 0) g.recover = guardRecover;
            g.bRaise = null; g.bHold = null; g.bBlock = null; g.bRecover = null;
        }

        HeroSkillRunner runner = pc.GetComponent<HeroSkillRunner>();
        if (runner == null) runner = pc.gameObject.AddComponent<HeroSkillRunner>();
        runner.Init(skills);
    }

    /// <summary>Puts this hero on the player in the current scene.</summary>
    public void ApplyTo(PlayerController pc)
    {
        if (pc == null) return;

        Animator anim = pc.GetComponent<Animator>();
        if (anim != null && controller != null) anim.runtimeAnimatorController = controller;

        SpriteRenderer sr = pc.GetComponent<SpriteRenderer>();
        if (sr != null && startSprite != null) sr.sprite = startSprite;

        if (ownSkillSet) ApplySkills(pc);

        if (barFrame != null)
        {
            SpearmanHealthBar hb = pc.GetComponent<SpearmanHealthBar>();
            if (hb == null) hb = pc.gameObject.AddComponent<SpearmanHealthBar>();
            hb.Init(barFrame, barFillCyan, barFillYellow, barFillOrange, barFillRed);
        }

        SlashDamage sd = pc.GetComponentInChildren<SlashDamage>(true);
        if (sd != null)
        {
            sd.attackRange *= reachMultiplier;
            sd.attack1Damage = Mathf.RoundToInt(sd.attack1Damage * damageMultiplier);
            sd.attack2Damage = Mathf.RoundToInt(sd.attack2Damage * damageMultiplier);
            sd.attack3Damage = Mathf.RoundToInt(sd.attack3Damage * damageMultiplier);
            sd.damage = Mathf.RoundToInt(sd.damage * damageMultiplier);
        }
    }
}
