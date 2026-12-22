
using System;
using UnityEngine;
using G=VolleyballGesturePreview.Gesture;
public static class Net002Test
{
    static void Check(bool ok,string why){if(!ok)throw new Exception(why);}
    static LessonNetPath Shot(float y,float vy,float vz,float x=0){
        var f=new LessonFlight{start=new Vector3(x,y,-Mathf.Sign(vz)),velocity=new Vector3(0,vy,vz)};
        return LessonNetPath.Solve(f,f.DescendingAt(LessonNetPath.Radius));
    }
    public static string Verify(){
        foreach(float side in new[]{1f,-1f}){
            var p=Shot(2.0f,0,20f*side);Check(p.HitMesh,"Mesh collision missing");var h=p.Contacts[0];
            Check(h.before.z*side>0&&h.after.z*side<0,"Not reflected");
            Check(h.after.magnitude<h.before.magnitude,"Net must dissipate");
            Check(p.Duration>h.time+.25f&&p.End.z*side<-.5f,"Must travel away and fall");
            Check(Mathf.Abs(p.End.y-LessonNetPath.Radius)<.002f,"Must land on sand");
            Check(Mathf.Abs(h.center.z)>=LessonNetPath.Radius,"Center penetrated net");
            Check(Vector3.Distance(p.At(h.time-.0001f),p.At(h.time+.0001f))<.01f,"Path discontinuity");
            Check(!Shot(3.2f,2,20f*side).HitNet,"Clear ball hit fake net");
            Check(!Shot(.75f,0,20f*side).HitNet,"Below mesh hit fake net");
            Check(!Shot(2f,0,20f*side,4.7f).HitNet,"Outside net hit fake net");
            bool crossed=false;
            for(float y=2.44f;y<2.58f;y+=.003f){
                var tape=Shot(y,1.1f,9f*side);
                if(tape.HitNet&&!tape.HitMesh&&tape.End.z*side>.25f&&tape.CrossedAboveNet(side)){
                    Check(tape.Contacts[0].tape,"Tape classification");Check(tape.Duration>tape.Contacts[0].time+.1f,"Tape froze");crossed=true;break;
                }
            }
            Check(crossed,"No tape graze continued over net");
        }
        var t=UnityEngine.Object.FindAnyObjectByType<VolleyballTraining>();
        var preview=UnityEngine.Object.FindAnyObjectByType<VolleyballGesturePreview>();
        Check(t&&preview&&Application.isPlaying,"Live lesson unavailable");
        try{
            t.StartLesson(G.Serve,1);t.BeginAttempt();t.AdvanceRound(t.HitCue);t.RegisterPress();t.AdvanceRound(.08f);t.RegisterRelease();t.AdvanceRound(t.ActualRelease-t.TrialTime+.001f);
            var path=t.ActiveFlight;Check(path!=null&&path.HitMesh,"Weak serve must hit mesh");
            float time=path.Contacts[0].time;
            t.AdvanceRound(time);Check(t.State==VolleyballTraining.Round.Flight&&t.Score.Bad==0,"Score ended at net hit");
            Vector3 at=preview.TrainingBall.position;t.AdvanceRound(.15f);
            Check(t.State==VolleyballTraining.Round.Flight&&Vector3.Distance(at,preview.TrainingBall.position)>.08f,"Rendered ball froze at net");
            t.AdvanceRound(path.Duration+1f);Check(t.State==VolleyballTraining.Round.Feedback&&t.Score.Bad==1,"Must score one error after landing");
            return "PASS: mesh rebound both sides, continuous high-speed contact, clear/under/outside, legal top-tape graze, real weak serve moves after net and scores only on landing";
        }finally{t.ExitLesson();}
    }
}
