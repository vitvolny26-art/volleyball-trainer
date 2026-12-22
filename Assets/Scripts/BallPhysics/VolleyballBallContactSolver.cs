using UnityEngine;

public enum VolleyballContactKind { ServePalm, SetFingers, BumpForearms, Floor, Net }

public struct VolleyballContact
{
    public Vector3 Point;
    public Vector3 Normal;
    public Vector3 SurfaceVelocity;
    public float Restitution;
    public float Friction;
    public VolleyballContactKind Kind;
}

public static class VolleyballBallContactSolver
{
    public static VolleyballBallState Resolve(VolleyballBallState state, VolleyballContact contact, float dt = 0f)
    {
        Vector3 n = contact.Normal.normalized;
        Vector3 relative = state.Velocity - contact.SurfaceVelocity;
        float normalSpeed = Vector3.Dot(relative, n);
        if (normalSpeed >= 0f) return state;

        float e = Mathf.Clamp01(contact.Restitution);
        Vector3 normalPart = n * normalSpeed;
        Vector3 tangent = relative - normalPart;
        float frictionLoss = Mathf.Clamp01(contact.Friction * (1f + e));
        Vector3 reflectedRelative = -normalPart * e + tangent * (1f - frictionLoss);

        state.Velocity = contact.SurfaceVelocity + reflectedRelative;
        Vector3 spinAxis = Vector3.Cross(n, tangent);
        state.AngularVelocity += spinAxis * (frictionLoss / Mathf.Max(VolleyballAerodynamics.Radius, .001f));
        if (dt > 0f) state.Position += n * (VolleyballAerodynamics.Radius * .002f);
        return state;
    }

    public static VolleyballContact ForHand(Vector3 point, Vector3 normal, Vector3 handVelocity, VolleyballContactKind kind)
    {
        float restitution = kind == VolleyballContactKind.BumpForearms ? .34f :
            kind == VolleyballContactKind.SetFingers ? .55f : .42f;
        float friction = kind == VolleyballContactKind.BumpForearms ? .28f :
            kind == VolleyballContactKind.SetFingers ? .12f : .20f;
        return new VolleyballContact {
            Point=point, Normal=normal, SurfaceVelocity=handVelocity,
            Restitution=restitution, Friction=friction, Kind=kind
        };
    }

    public static VolleyballContact Floor(Vector3 point, Vector3 normal)
    {
        return new VolleyballContact {
            Point=point, Normal=normal, SurfaceVelocity=Vector3.zero,
            Restitution=.48f, Friction=.34f, Kind=VolleyballContactKind.Floor
        };
    }
}