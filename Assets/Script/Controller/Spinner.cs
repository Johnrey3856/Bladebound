using UnityEngine;

// Spins an object around (used for saw-blade traps).
public class Spinner : MonoBehaviour
{
    [Tooltip("Degrees per second (negative = other direction).")]
    public float degreesPerSecond = 240f;

    private void Update()
    {
        transform.Rotate(0f, 0f, degreesPerSecond * Time.deltaTime);
    }
}
