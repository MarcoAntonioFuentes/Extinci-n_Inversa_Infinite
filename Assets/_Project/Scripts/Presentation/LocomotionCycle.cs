using UnityEngine;

// Distinct contact, support, toe-off and swing instead of a rigid pendulum.
public static class LocomotionCycle
{
    public static void Sample(float radians, out float thigh, out float knee)
    {
        float t = Mathf.Repeat(radians / (2 * Mathf.PI), 1);
        if (t < .58f)
        {
            float u = t / .58f;
            thigh = Mathf.Lerp(-1, .85f, u);
            knee = Mathf.Lerp(.12f, .20f, u) + Mathf.Sin(u * Mathf.PI) * .10f;
        }
        else
        {
            float u = (t - .58f) / .42f;
            float ease = u * u * (3 - 2 * u);
            thigh = Mathf.Lerp(.85f, -1, ease);
            knee = Mathf.Lerp(.20f, .12f, u) + Mathf.Sin(u * Mathf.PI) * .85f;
        }
    }
}
