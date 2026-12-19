using UnityEngine;

// =============================================================
// TORNADO STRIKE - settings
//
// All the numbers and animation frames of the special attack in one
// place. Select this asset in the Project window to tune it.
// (Assets/Bladebound/Player/Skills/TornadoStrike.asset)
// =============================================================

[CreateAssetMenu(fileName = "TornadoStrike", menuName = "Bladebound/Tornado Strike Skill")]
public class TornadoStrikeData : ScriptableObject
{
    [Header("Damage and cooldown")]
    [Tooltip("Damage to EVERY enemy the wind passes through. (Normal sword attacks do 10 / 15 / 25.)")]
    public int damage = 40;

    [Tooltip("Seconds before the skill can be used again.")]
    public float cooldown = 6f;

    [Tooltip("The warrior cannot be hurt while casting.")]
    public bool invincibleWhileCasting = true;

    [Header("The wind")]
    [Tooltip("How fast the wind flies (units per second).")]
    public float windSpeed = 16f;

    [Tooltip("How far the wind flies before it fades away.")]
    public float windDistance = 11f;

    [Tooltip("Size of the wind compared with the warrior (1 = as drawn in the skill sheet).")]
    public float windScale = 1f;

    [Tooltip("How far in front of the warrior the wind starts.")]
    public float spawnForward = 2.2f;

    [Tooltip("Frames per second of the wind animation while it flies.")]
    public float windFps = 14f;

    [Header("Cast timing (seconds per frame)")]
    public float windUpFrameTime = 0.07f;
    public float slashFrameTime = 0.06f;
    public float recoveryFrameTime = 0.07f;
    public float dissipateFrameTime = 0.06f;

    [Header("Animation frames (from Skills.png)")]
    [Tooltip("1. WIND UP - the warrior gathers wind")]
    public Sprite[] windUp;

    [Tooltip("2. TORNADO SLASH - the warrior lunges (the wind is released on the second frame)")]
    public Sprite[] slashBody;

    [Tooltip("2. TORNADO SLASH - the flying wind crescent (loops while it travels)")]
    public Sprite[] windFlight;

    [Tooltip("4. DISSIPATE - the wind fades away")]
    public Sprite[] dissipate;

    [Tooltip("5. RECOVERY - the warrior returns to a ready stance")]
    public Sprite[] recovery;
}
