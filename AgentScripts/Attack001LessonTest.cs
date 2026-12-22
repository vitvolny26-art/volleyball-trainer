using NUnit.Framework;
using UnityEngine;
using VolleyballTrainer.Attack;

public sealed class Attack001LessonTest
{
    [Test]
    public void LessonOpensContactWindowAfterVirtualJump()
    {
        var lesson = new Attack001Lesson(AttackLessonConfig.Default);
        lesson.Start(Vector3.zero, new Vector3(1f, 2.35f, 0f));

        lesson.Tick(.55f);
        Assert.AreEqual(AttackPhase.AutoPosition, lesson.Phase);

        lesson.Tick(.30f);
        Assert.AreEqual(AttackPhase.VirtualJump, lesson.Phase);

        lesson.Tick(.48f);
        Assert.IsTrue(lesson.ContactWindowOpen);
    }

    [Test]
    public void AutomaticPositioningMovesTowardPredictedContact()
    {
        var lesson = new Attack001Lesson(AttackLessonConfig.Default);
        lesson.Start(Vector3.zero, new Vector3(1f, 2.35f, 0f));

        lesson.Tick(.85f);

        Assert.Greater(lesson.VirtualPlayerPosition.x, 0f);
        Assert.LessOrEqual(lesson.VirtualPlayerPosition.x, 1f);
    }

    [Test]
    public void StrikeIsAcceptedOnlyInsideContactWindow()
    {
        var lesson = new Attack001Lesson(AttackLessonConfig.Default);
        lesson.Start(Vector3.zero, new Vector3(0f, 2.35f, 0f));

        lesson.RegisterHandStrike(Vector3.one, Vector3.up);
        Assert.AreEqual(Vector3.zero, lesson.LastHandPosition);

        lesson.Tick(1.33f);
        Assert.IsTrue(lesson.ContactWindowOpen);
        lesson.RegisterHandStrike(new Vector3(.2f, 2.4f, 0f), new Vector3(0f, 0f, 4f));

        Assert.AreEqual(.2f, lesson.LastHandPosition.x, .001f);
        Assert.AreEqual(4f, lesson.LastHandVelocity.z, .001f);
    }
}