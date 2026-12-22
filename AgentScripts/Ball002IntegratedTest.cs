
using System;
using UnityEngine;
using G=VolleyballGesturePreview.Gesture;
public static class Ball002IntegratedTest{
    static void Require(bool ok,string why){if(!ok)throw new Exception(why);}
    public static string Verify(){
        var free=new VolleyballBallState(new Vector3(0,2,-4),new Vector3(0,4,12),Vector3.zero);
        var actual=VolleyballBallIntegrator.At(free,.6f,2);
        Require(actual.Position.z<3.2f-.25f,"Air drag not affecting real trajectory");
        var top=VolleyballBallIntegrator.At(new VolleyballBallState(free.Position,free.Velocity,Vector3.right*30),.8f,2);
        var back=VolleyballBallIntegrator.At(new VolleyballBallState(free.Position,free.Velocity,Vector3.left*30),.8f,2);
        Require(top.Position.y<back.Position.y-.05f,"Top/backspin must diverge");
        var floor=LessonNetPath.SolveIntegrated(new VolleyballBallState(new Vector3(0,1,-4),new Vector3(1,-2,0),Vector3.zero),1);
        Require(floor.Integrated&&floor.HasLanding&&floor.FloorBounces>=2&&floor.Duration>floor.LandingTime+.1f,"Floor bounce absent");
        Require(floor.At(floor.LandingTime+.1f).y>LessonNetPath.Radius+.01f,"Ball stuck to ground");
        Require(Mathf.Abs(floor.End.y-LessonNetPath.Radius)<.001f,"Ground rest");
        var t=UnityEngine.Object.FindAnyObjectByType<VolleyballTraining>();Require(t&&Application.isPlaying,"Live session unavailable");
        try{
            foreach(var lesson in new[]{G.Serve,G.Set,G.Bump}){
                t.StartLesson(lesson,1);t.BeginAttempt();if(lesson==G.Bump)t.RaisePlatform();
                t.AdvanceRound(t.HitCue);t.RegisterPress();t.AdvanceRound(lesson==G.Serve?.15f:lesson==G.Set?.13f:.18f);t.RegisterRelease();t.AdvanceRound(t.ActualRelease-t.TrialTime+.001f);
                var path=t.ActiveFlight;Require(path!=null&&path.Integrated&&path.HasLanding&&path.FloorBounces>0,lesson+" not integrated");
                Require(Quaternion.Angle(path.RotationAt(.1f),path.RotationAt(.4f))>1f,lesson+" no displayed spin");
                t.AdvanceRound(path.Duration+1f);Require(t.Score.Good==1&&t.Score.Bad==0,lesson+" score regression");
            }
            return "PASS fixed-step air drag, topspin/backspin divergence, sand rebound/rest, all three live lessons use integrated flight and displayed rotation";
        }finally{t.ExitLesson();}
    }
}
