using NUnit.Framework;
using UnityEngine;

public sealed class BallPhysics002Test
{
    [Test] public void RegulationConstantsAreMetric()
    {
        Assert.That(VolleyballAerodynamics.Mass, Is.EqualTo(.270f).Within(.0001f));
        Assert.That(VolleyballAerodynamics.Radius, Is.EqualTo(.105f).Within(.0001f));
    }

    [Test] public void GravityChangesVelocityDeterministically()
    {
        var a = VolleyballBallIntegrator.Step(new VolleyballBallState(Vector3.zero, Vector3.zero, Vector3.zero), .02f);
        Assert.That(a.Velocity.y, Is.LessThan(-.19f));
        Assert.That(a.Position.y, Is.EqualTo(-.001962f).Within(.0001f));
    }

    [Test] public void DragOpposesFlight()
    {
        var v = new Vector3(12f, 0f, 0f);
        Assert.That(Vector3.Dot(VolleyballAerodynamics.Drag(v), v), Is.LessThan(0f));
    }

    [Test] public void MagnusIsPerpendicularToVelocity()
    {
        var v = new Vector3(10f,0f,0f);
        var m = VolleyballAerodynamics.Magnus(v, new Vector3(0f,0f,30f));
        Assert.That(Vector3.Dot(m,v), Is.EqualTo(0f).Within(.0001f));
        Assert.That(m.sqrMagnitude, Is.GreaterThan(0f));
    }

    [Test] public void SameSeedProducesSameFloat()
    {
        var x = VolleyballAerodynamics.FloatAcceleration(new Vector3(12f,0f,0f), .37f, 42);
        var y = VolleyballAerodynamics.FloatAcceleration(new Vector3(12f,0f,0f), .37f, 42);
        Assert.That(x, Is.EqualTo(y));
    }
}