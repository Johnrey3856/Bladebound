using UnityEngine;

public enum SfxRole { Screech, Laser, Growl, Slice, Bite, Ambush, Beam, Roar, AirSpell, Electric, Robot, MagicImpact, SpellCast, FireBeam, Scorpion, SpiderAtk }

/// <summary>The enemy sound clips (Resources/EnemySfxLibrary).</summary>
public class EnemySfxLibrary : ScriptableObject
{
    public AudioClip screech;
    public AudioClip laser;
    public AudioClip growl;
    public AudioClip slice;
    public AudioClip bite;
    public AudioClip ambush;
    public AudioClip beam;
    public AudioClip roar;
    public AudioClip airSpell;
    public AudioClip electric;
    public AudioClip robot;
    public AudioClip magicImpact;
    public AudioClip spellCast;
    public AudioClip fireBeam;
    public AudioClip scorpion;
    public AudioClip spiderAtk;

    public AudioClip Get(SfxRole r)
    {
        switch (r)
        {
            case SfxRole.Screech: return screech;
            case SfxRole.Laser: return laser;
            case SfxRole.Growl: return growl;
            case SfxRole.Slice: return slice;
            case SfxRole.Bite: return bite;
            case SfxRole.Ambush: return ambush;
            case SfxRole.Beam: return beam;
            case SfxRole.AirSpell: return airSpell;
            case SfxRole.Electric: return electric;
            case SfxRole.Robot: return robot;
            case SfxRole.MagicImpact: return magicImpact;
            case SfxRole.SpellCast: return spellCast;
            case SfxRole.FireBeam: return fireBeam;
            case SfxRole.Scorpion: return scorpion;
            case SfxRole.SpiderAtk: return spiderAtk;
            default: return roar;
        }
    }
}
