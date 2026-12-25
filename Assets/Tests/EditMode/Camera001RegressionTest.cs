using System;
using NUnit.Framework;
using UnityEngine;

// Runtime scripts are in Assembly-CSharp, which cannot be directly referenced by an asmdef test assembly.
public sealed class Camera001RegressionTest
{
    static Type RuntimeType(string name) => Type.GetType(name + ", Assembly-CSharp", true);
    static object Get(object target, string name) => target.GetType().GetProperty(name).GetValue(target);
    static object Call(object target, string name, params object[] args) => target.GetType().GetMethod(name).Invoke(target, args);

    [TestCase(true)]
    [TestCase(false)]
    public void MatchEndsAtFifteenWinsOrLosses(bool win)
    {
        object score = Activator.CreateInstance(RuntimeType("LessonScore"));
        for (int i = 0; i < 14; i++)
        {
            Assert.That(Call(score, "Record", true), Is.True);
            Assert.That(Call(score, "Record", false), Is.True);
        }
        Assert.That(Get(score, "Finished"), Is.False, "14:14 is not terminal");
        Assert.That(Call(score, "Record", win), Is.True);
        Assert.That(Get(score, "Finished"), Is.True);
        Assert.That(Get(score, "Won"), Is.EqualTo(win));
        Assert.That(Get(score, "Good"), Is.EqualTo(win ? 15 : 14));
        Assert.That(Get(score, "Bad"), Is.EqualTo(win ? 14 : 15));
        Assert.That(Call(score, "Record", !win), Is.False);
        Call(score, "Reset");
        Assert.That(Get(score, "Good"), Is.Zero);
        Assert.That(Get(score, "Bad"), Is.Zero);
        Assert.That(Get(score, "Finished"), Is.False);
    }

    [Test]
    public void AttackMovementIsBoundedAndIndependentOfTickSize()
    {
        var settings = RuntimeType("VolleyballTrainer.Attack.AttackLessonConfig");
        var config = settings.GetProperty("Default").GetValue(null);
        var type = RuntimeType("VolleyballTrainer.Attack.Attack001Lesson");
        var one = Activator.CreateInstance(type, config);
        var many = Activator.CreateInstance(type, config);
        var goal = new Vector3(9f, 2.35f, 9f);
        Call(one, "Start", Vector3.zero, goal);
        Call(many, "Start", Vector3.zero, goal);
        Call(one, "Tick", 1.34f);
        for (int i = 0; i < 134; i++) Call(many, "Tick", .01f);
        var p = (Vector3)Get(one, "VirtualPlayerPosition");
        var q = (Vector3)Get(many, "VirtualPlayerPosition");
        Assert.That(p.magnitude, Is.LessThanOrEqualTo(2.501f));
        Assert.That(p.magnitude, Is.GreaterThan(0f));
        Assert.That(Vector3.Distance(p, q), Is.LessThan(.001f));
        Assert.That(Get(one, "ContactWindowOpen"), Is.True);
        Call(one, "RegisterHandStrike", Vector3.one, Vector3.up);
        Assert.That(Get(one, "LastHandPosition"), Is.EqualTo(Vector3.one));
        Call(one, "Start", Vector3.zero, goal);
        Assert.That(Get(one, "LastHandPosition"), Is.EqualTo(Vector3.zero));
        Assert.That(Get(one, "LastHandVelocity"), Is.EqualTo(Vector3.zero));
    }

    [Test]
    public void TechniqueStatsAreClearableForRepeat()
    {
        object stats = Activator.CreateInstance(RuntimeType("VolleyballTrainer.Technique.TechniqueSessionStats"));
        object sample = Activator.CreateInstance(RuntimeType("VolleyballTrainer.Technique.TechniqueEvaluation"));
        Call(stats, "Record", sample);
        Assert.That(Get(stats, "Count"), Is.EqualTo(1));
        Call(stats, "Reset");
        Assert.That(Get(stats, "Count"), Is.Zero);
    }
}
