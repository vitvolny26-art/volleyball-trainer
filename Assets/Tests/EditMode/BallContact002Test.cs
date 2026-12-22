using NUnit.Framework;
using UnityEngine;

public sealed class BallContact002Test
{
    [Test] public void MovingHandVelocityIsAppliedOnce()
    {
        var state = new VolleyballBallState(Vector3.zero, new Vector3(0f,-6f,0f), Vector3.zero);
        var c = VolleyballBallContactSolver.ForHand(Vector3.zero, Vector3.up, new Vector3(0f,2f,0f), VolleyballContactKind.BumpForearms);
        var result = VolleyballBallContactSolver.Resolve(state,c);
        Assert.That(result.Velocity.y, Is.GreaterThan(2f));
        Assert.That(result.Velocity.y, Is.LessThan(8f));
    }

    [Test] public void SeparatingBallIsNotModified()
    {
        var state = new VolleyballBallState(Vector3.zero, Vector3.up, Vector3.zero);
        var result = VolleyballBallContactSolver.Resolve(state, VolleyballBallContactSolver.Floor(Vector3.zero,Vector3.up));
        Assert.That(result.Velocity, Is.EqualTo(Vector3.up));
    }

    [Test] public void TangentialVelocityGetsFrictionAndSpin()
    {
        var state = new VolleyballBallState(Vector3.zero, new Vector3(4f,-4f,0f), Vector3.zero);
        var result = VolleyballBallContactSolver.Resolve(state, VolleyballBallContactSolver.Floor(Vector3.zero,Vector3.up));
        Assert.That(result.Velocity.x, Is.LessThan(4f));
        Assert.That(result.AngularVelocity.sqrMagnitude, Is.GreaterThan(0f));
    }
}