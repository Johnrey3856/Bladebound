using UnityEngine;

// =============================================================
// FLOAT BOB
//
// Makes an object drift gently up and down (floating crystals,
// gems) and, if you like, breathe in size (a glowing portal).
// Purely for looks.
// =============================================================

public class FloatBob : MonoBehaviour
{
    [Tooltip("How far up and down it drifts.")]
    public float amplitude = 0.25f;

    [Tooltip("How fast it drifts.")]
    public float speed = 1.2f;

    [Tooltip("0 = no pulsing. 0.1 = grows and shrinks by 10%.")]
    public float pulse = 0f;

    [Tooltip("Where in the cycle it starts. Leave negative for a random one.")]
    public float phase = -1f;

    private Vector3 home;
    private Vector3 baseScale;

    private void Start()
    {
        home = transform.position;
        baseScale = transform.localScale;

        if (phase < 0f)
            phase = Random.Range(0f, 6.28f);
    }

    private void Update()
    {
        float wave = Mathf.Sin(Time.time * speed + phase);

        if (amplitude > 0f)
            transform.position = home + Vector3.up * (wave * amplitude);

        if (pulse > 0f)
            transform.localScale = baseScale * (1f + wave * pulse);
    }
}
