using UnityEngine;

// =============================================================
// SWINGING MACE
//
// Put this on the PIVOT (the point the chain hangs from). The mace
// hangs below the pivot and swings back and forth like a pendulum.
//
//   maxAngle   how far it swings to each side (degrees)
//   period     seconds for one full swing there and back
//   phase      0..1, so neighbouring maces do not swing in step
// =============================================================

public class SwingingMace : MonoBehaviour
{
    public float maxAngle = 55f;
    public float period = 3.2f;
    [Range(0f, 1f)] public float phase = 0f;

    private void Update()
    {
        float t = Time.time / Mathf.Max(0.1f, period) + phase;
        float angle = maxAngle * Mathf.Sin(t * Mathf.PI * 2f);

        transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }
}
