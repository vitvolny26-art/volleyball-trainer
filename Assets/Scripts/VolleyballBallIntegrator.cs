using UnityEngine;

public struct VolleyballBallState
{
    public Vector3 Position;
    public Vector3 Velocity;
    public Vector3 AngularVelocity;
    public float Time;
    public VolleyballBallState(Vector3 position, Vector3 velocity, Vector3 angularVelocity)
    { Position=position; Velocity=velocity; AngularVelocity=angularVelocity; Time=0f; }
}

public static class VolleyballBallIntegrator
{
    public static VolleyballBallState Step(VolleyballBallState state, float dt, uint floatSeed = 0)
    {
        if (dt <= 0f) return state;
        dt = Mathf.Min(dt, 0.05f);
        Vector3 a0 = VolleyballAerodynamics.Acceleration(state.Velocity, state.AngularVelocity, state.Time, floatSeed);
        Vector3 midVelocity = state.Velocity + a0 * (dt * 0.5f);
        Vector3 a1 = VolleyballAerodynamics.Acceleration(midVelocity, state.AngularVelocity, state.Time + dt * 0.5f, floatSeed);
        state.Position += state.Velocity * dt + a0 * (0.5f * dt * dt);
        state.Velocity += a1 * dt;
        state.AngularVelocity *= Mathf.Exp(-0.035f * dt);
        state.Time += dt;
        return state;
    }

    public static VolleyballBallState StepFixed(VolleyballBallState state, float fixedDeltaTime, int substeps, uint seed=0)
    {
        substeps = Mathf.Clamp(substeps, 1, 8);
        float h = fixedDeltaTime / substeps;
        for (int i=0;i<substeps;i++) state=Step(state,h,seed);
        return state;
    }
}