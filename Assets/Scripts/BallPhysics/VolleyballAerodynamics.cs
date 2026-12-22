using UnityEngine;

/// Deterministic, DOM-free aerodynamic model for a regulation volleyball.
/// Unity units are metres, kilograms and seconds.
public static class VolleyballAerodynamics
{
    public const float Radius = 0.105f;
    public const float Diameter = Radius * 2f;
    public const float Mass = 0.270f;
    public const float AirDensity = 1.225f;
    public const float AirViscosity = 1.516e-5f;
    public const float Gravity = 9.81f;
    public const float Area = Mathf.PI * Radius * Radius;
    public const float DragCoefficient = 0.50f;
    public const float MagnusCoefficient = 0.22f;

    public static float Reynolds(float speed) =>
        Mathf.Max(0f, speed) * Diameter / AirViscosity;

    // Smoothly models the drag crisis without a discontinuity at the transition.
    public static float DragCoefficientAt(float speed)
    {
        float re = Reynolds(speed);
        float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(180000f, 230000f, re));
        return Mathf.Lerp(0.50f, 0.20f, t);
    }

    public static Vector3 Drag(Vector3 velocity)
    {
        float speed = velocity.magnitude;
        if (speed < 1e-5f) return Vector3.zero;
        float q = 0.5f * AirDensity * speed * speed;
        return -velocity.normalized * (q * DragCoefficientAt(speed) * Area / Mass);
    }

    // Magnus acceleration: backspin/topspin changes lift; sidespin bends the flight.
    public static Vector3 Magnus(Vector3 velocity, Vector3 angularVelocity)
    {
        if (velocity.sqrMagnitude < 1e-8f || angularVelocity.sqrMagnitude < 1e-8f)
            return Vector3.zero;
        float speed=velocity.magnitude;
        Vector3 axis=Vector3.Cross(angularVelocity,velocity);
        if(axis.sqrMagnitude<1e-10f)return Vector3.zero;
        float spinRatio=angularVelocity.magnitude*Radius/speed;
        float cl=Mathf.Min(.35f, .22f*spinRatio);
        return axis.normalized*(.5f*AirDensity*speed*speed*Area*cl/Mass);
    }

    // Small seeded perturbation for a float serve. No global Random state is touched.
    public static Vector3 FloatAcceleration(Vector3 velocity, float time, uint seed)
    {
        if (velocity.sqrMagnitude < 1e-8f) return Vector3.zero;
        float phase = (seed % 997u) * 0.017f;
        float strength = Mathf.Clamp01(velocity.magnitude / 18f) * 0.55f;
        return new Vector3(
            Mathf.Sin(time * 5.7f + phase),
            Mathf.Sin(time * 4.1f + phase * 1.7f) * 0.35f,
            Mathf.Cos(time * 4.9f + phase * 0.8f)) * strength;
    }

    public static Vector3 Acceleration(Vector3 velocity, Vector3 angularVelocity, float time, uint seed = 0)
    {
        return Vector3.down * Gravity + Drag(velocity) + Magnus(velocity, angularVelocity)
             + FloatAcceleration(velocity, time, seed)*(1f-Mathf.Clamp01(angularVelocity.magnitude/6f));
    }
}