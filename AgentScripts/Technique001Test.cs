using NUnit.Framework;
using VolleyballTrainer.Technique;

public sealed class Technique001Test
{
    [Test]
    public void LowConfidenceIsNotEvaluable()
    {
        var result = ForearmPassTechniqueAnalyzer.Analyze(
            new ForearmPassTechniqueAnalyzer.Observation(
                0.8f, 10f, 0f, 0.15f, 0.04f, true, 0.5f, 0.4f, 0.9f));

        Assert.IsFalse(result.IsEvaluable);
        Assert.AreEqual(TechniqueError.TrackingLowConfidence, result.PrimaryError);
    }

    [Test]
    public void SeparatedHandsArePrimaryError()
    {
        var result = ForearmPassTechniqueAnalyzer.Analyze(
            new ForearmPassTechniqueAnalyzer.Observation(
                0.8f, 10f, 0f, 0.15f, 0.2f, true, 0.5f, 0.9f, 0.9f));

        Assert.IsTrue(result.IsEvaluable);
        Assert.AreEqual(TechniqueError.HandsSeparated, result.PrimaryError);
    }

    [Test]
    public void CorrectPlatformPasses()
    {
        var result = ForearmPassTechniqueAnalyzer.Analyze(
            new ForearmPassTechniqueAnalyzer.Observation(
                0.8f, 10f, 0.02f, 0.15f, 0.04f, true, 0.5f, 0.9f, 0.9f));

        Assert.IsTrue(result.IsEvaluable);
        Assert.AreEqual(TechniqueError.None, result.PrimaryError);
    }
}