using NUnit.Framework;
using VolleyballTrainer.Technique;

public sealed class AttackTechnique001Test
{
    static AttackTechniqueAnalyzer.Observation Valid()
    {
        return new AttackTechniqueAnalyzer.Observation(
            contactHeight: 2.45f,
            timingErrorSeconds: 0.02f,
            swingSpeed: 3.2f,
            elbowHeight: 2.20f,
            wristLeadMeters: 0.12f,
            followThrough: true,
            handConfidence: .95f,
            bodyConfidence: .95f);
    }

    [Test]
    public void LowConfidenceIsNotEvaluable()
    {
        var o = Valid();
        o = new AttackTechniqueAnalyzer.Observation(
            o.contactHeight, o.timingErrorSeconds, o.swingSpeed,
            o.elbowHeight, o.wristLeadMeters, o.followThrough, .4f, .95f);

        var result = AttackTechniqueAnalyzer.Analyze(o);

        Assert.IsFalse(result.IsEvaluable);
        Assert.AreEqual(TechniqueError.TrackingLowConfidence, result.PrimaryError);
    }

    [Test]
    public void LowContactBeatsTiming()
    {
        var o = Valid();
        o = new AttackTechniqueAnalyzer.Observation(
            1.8f, .3f, o.swingSpeed, o.elbowHeight,
            o.wristLeadMeters, o.followThrough, o.handConfidence, o.bodyConfidence);

        var result = AttackTechniqueAnalyzer.Analyze(o);

        Assert.AreEqual(TechniqueError.AttackContactTooLow, result.PrimaryError);
    }

    [Test]
    public void MissingFollowThroughIsReported()
    {
        var o = Valid();
        o = new AttackTechniqueAnalyzer.Observation(
            o.contactHeight, o.timingErrorSeconds, o.swingSpeed,
            o.elbowHeight, o.wristLeadMeters, false,
            o.handConfidence, o.bodyConfidence);

        var result = AttackTechniqueAnalyzer.Analyze(o);

        Assert.AreEqual(TechniqueError.AttackNoFollowThrough, result.PrimaryError);
    }

    [Test]
    public void CorrectAttackPasses()
    {
        var result = AttackTechniqueAnalyzer.Analyze(Valid());

        Assert.IsTrue(result.IsEvaluable);
        Assert.AreEqual(TechniqueError.None, result.PrimaryError);
    }
}