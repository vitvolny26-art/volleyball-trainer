using NUnit.Framework;
using VolleyballTrainer.Technique;

public sealed class SetTechnique001Test
{
    static OverheadSetTechniqueAnalyzer.Observation Valid()
    {
        return new OverheadSetTechniqueAnalyzer.Observation(
            contactHeight: 1.95f,
            timingErrorSeconds: 0.02f,
            handSeparationMeters: 0.20f,
            symmetryErrorMeters: 0.04f,
            wristSpeed: 0.8f,
            fingertipContact: true,
            handConfidence: 0.95f,
            bodyConfidence: 0.95f);
    }

    [Test]
    public void LowConfidenceHasHighestPriority()
    {
        var o = Valid();
        o = new OverheadSetTechniqueAnalyzer.Observation(
            o.contactHeight, o.timingErrorSeconds, o.handSeparationMeters,
            o.symmetryErrorMeters, o.wristSpeed, o.fingertipContact, 0.40f, 0.95f);

        var result = OverheadSetTechniqueAnalyzer.Analyze(o);

        Assert.IsFalse(result.IsEvaluable);
        Assert.AreEqual(TechniqueError.TrackingLowConfidence, result.PrimaryError);
    }

    [Test]
    public void LowHandsBeatTimingError()
    {
        var o = Valid();
        o = new OverheadSetTechniqueAnalyzer.Observation(
            1.40f, 0.30f, o.handSeparationMeters, o.symmetryErrorMeters,
            o.wristSpeed, o.fingertipContact, o.handConfidence, o.bodyConfidence);

        var result = OverheadSetTechniqueAnalyzer.Analyze(o);

        Assert.AreEqual(TechniqueError.SetHandsTooLow, result.PrimaryError);
    }

    [Test]
    public void WideWindowBeatsAsymmetry()
    {
        var o = Valid();
        o = new OverheadSetTechniqueAnalyzer.Observation(
            o.contactHeight, o.timingErrorSeconds, 0.60f, 0.30f,
            o.wristSpeed, o.fingertipContact, o.handConfidence, o.bodyConfidence);

        var result = OverheadSetTechniqueAnalyzer.Analyze(o);

        Assert.AreEqual(TechniqueError.SetHandsTooSeparated, result.PrimaryError);
    }

    [Test]
    public void PalmContactIsReported()
    {
        var o = Valid();
        o = new OverheadSetTechniqueAnalyzer.Observation(
            o.contactHeight, o.timingErrorSeconds, o.handSeparationMeters,
            o.symmetryErrorMeters, o.wristSpeed, false,
            o.handConfidence, o.bodyConfidence);

        var result = OverheadSetTechniqueAnalyzer.Analyze(o);

        Assert.AreEqual(TechniqueError.SetContactOnPalms, result.PrimaryError);
    }

    [Test]
    public void ValidSetPasses()
    {
        var result = OverheadSetTechniqueAnalyzer.Analyze(Valid());

        Assert.IsTrue(result.IsEvaluable);
        Assert.AreEqual(TechniqueError.None, result.PrimaryError);
    }
}