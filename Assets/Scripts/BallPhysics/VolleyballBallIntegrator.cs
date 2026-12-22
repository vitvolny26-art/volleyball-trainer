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
    // Integrate the same state at fixed short steps for predictions and calibrated feeds.
    public static VolleyballBallState At(VolleyballBallState state,float seconds,uint seed=0)
    {
        const float h=1f/120f;
        int steps=Mathf.FloorToInt(Mathf.Max(0,seconds)/h);
        for(int i=0;i<steps;i++)state=Step(state,h,seed);
        return Step(state,Mathf.Max(0,seconds-steps*h),seed);
    }
    // Calibrates exercise power/feeder launch to a desired endpoint; the actual flight
    // still uses drag, gravity, spin and float. It never teleports to the endpoint.
    public static VolleyballBallState To(Vector3 origin,Vector3 destination,float duration,Vector3 spin,uint seed)
    {
        duration=Mathf.Max(.15f,duration);
        var v=(destination-origin+Vector3.up*(4.905f*duration*duration))/duration;
        for(int i=0;i<7;i++){
            var s=new VolleyballBallState(origin,v,spin);
            var error=destination-At(s,duration,seed).Position;
            if(error.sqrMagnitude<.0004f)break;
            v+=error/duration*1.25f;
        }
        return new VolleyballBallState(origin,v,spin);
    }
    // Effective hand surface velocity for the mouse-control desired launch. This is
    // an input mapping, not measured human hand tracking; it resolves exactly once.
    public static VolleyballBallState Strike(VolleyballBallState incoming,Vector3 desired,Vector3 spin,VolleyballContactKind kind)
    {
        Vector3 delta=desired-incoming.Velocity;
        if(delta.sqrMagnitude<1e-8f){incoming.AngularVelocity=spin;return incoming;}
        Vector3 n=delta.normalized;
        var c=VolleyballBallContactSolver.ForHand(incoming.Position,n,Vector3.zero,kind);
        float normalIn=Vector3.Dot(incoming.Velocity,n),normalOut=Vector3.Dot(desired,n);
        c.SurfaceVelocity=Vector3.ProjectOnPlane(incoming.Velocity,n)+n*((normalOut+c.Restitution*normalIn)/(1f+c.Restitution));
        var output=VolleyballBallContactSolver.Resolve(incoming,c);
        output.AngularVelocity+=spin;
        output.Time=0f;
        return output;
    }
}