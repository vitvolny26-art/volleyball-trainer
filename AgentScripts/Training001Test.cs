using System;
using System.Collections.Generic;
using UnityEngine;
using G=VolleyballGesturePreview.Gesture;
public static class Training001Test
{
    static void Assert(bool b,string m){if(!b)throw new Exception(m);}
    static void PlayRound(VolleyballTraining t,bool success,float hold){
        t.BeginAttempt();Assert(t.State==VolleyballTraining.Round.Approach,"Round start");
        if(t.Lesson==G.Bump)t.RaisePlatform();
        if(success){t.AdvanceRound(t.HitCue);t.RegisterPress();t.AdvanceRound(hold);t.RegisterRelease();t.AdvanceRound(t.ActualRelease-t.TrialTime+.001f);}
        else t.AdvanceRound(t.ActualRelease+.01f);
        for(int i=0;i<100&&t.State==VolleyballTraining.Round.Flight;i++)t.AdvanceRound(.05f);
        Assert(t.State==VolleyballTraining.Round.Feedback,"Round did not resolve: "+t.State);
    }
    static void FinishFeedback(VolleyballTraining t){
        t.AdvanceRound(1.2f);
        if(!t.Score.Finished){
            Assert(t.FinalReport==null,"Report before terminal score");
            t.NextAction();
            Assert(t.State==VolleyballTraining.Round.Ready,"Next attempt not ready");
        }
    }
    public static string Verify(){
        if(!Application.isPlaying)throw new Exception("Play Mode");
        var t=UnityEngine.Object.FindAnyObjectByType<VolleyballTraining>();var player=UnityEngine.Object.FindAnyObjectByType<CourtPlayer>();
        var report=new List<string>();
        try{
            foreach(var lesson in new[]{G.Serve,G.Set,G.Bump}){
                t.StartLesson(lesson,1);
                float hold=lesson==G.Serve?.15f:lesson==G.Set?.13f:.18f;
                Assert(lesson==G.Serve||Vector3.Distance(player.transform.position,t.IncomingStation)<.03f,"Easy must not require movement");
                PlayRound(t,true,hold);Assert(t.Score.Good==1&&t.Score.Bad==0,lesson+" correct attempt: "+t.Message);
                FinishFeedback(t);PlayRound(t,false,0);Assert(t.Score.Good==1&&t.Score.Bad==1,lesson+" missed button");
                report.Add(lesson+" good+miss PASS");
            }
            t.StartLesson(G.Bump,2);float medium=Vector3.Distance(player.transform.position,t.IncomingStation);
            t.StartLesson(G.Bump,3);float hard=Vector3.Distance(player.transform.position,t.IncomingStation);
            Assert(medium>=.65f&&medium<=1.25f&&hard>=1.55f&&hard>medium,"Difficulty distances "+medium+"/"+hard);
            t.BeginAttempt();t.RaisePlatform();t.AdvanceRound(t.HitCue);t.RegisterPress();t.AdvanceRound(.18f);t.RegisterRelease();t.AdvanceRound(t.ActualRelease-t.TrialTime+.001f);
            for(int i=0;i<100&&t.State==VolleyballTraining.Round.Flight;i++)t.AdvanceRound(.05f);
            Assert(t.Score.Bad==1&&t.Score.Good==0,"Hard without movement must fail");
            float hardTime=t.ActualRelease;t.StartLesson(G.Bump,1);t.BeginAttempt();float easyTime=t.ActualRelease;Assert(easyTime>hardTime,"Difficulty speed");
            report.Add("difficulty displacement "+medium.ToString("F2")+"/"+hard.ToString("F2")+"m; release "+easyTime.ToString("F2")+"/"+hardTime.ToString("F2")+"s; no movement hard FAIL as intended");
            t.StartLesson(G.Serve,1);
            for(int i=0;i<15;i++){PlayRound(t,true,.15f);Assert(t.Score.Good==i+1,"Win "+i+": "+t.Message);FinishFeedback(t);}
            Assert(t.State==VolleyballTraining.Round.Completed&&t.Score.Won&&t.Score.Good==15,"15 win finish");
            t.StartLesson(G.Serve,1);
            for(int i=0;i<15;i++){PlayRound(t,false,0);Assert(t.Score.Bad==i+1,"Loss "+i);FinishFeedback(t);}
            Assert(t.State==VolleyballTraining.Round.Completed&&!t.Score.Won&&t.Score.Bad==15,"15 loss finish");
            Assert(!t.Score.Record(true)&&t.Score.Bad==15&&t.Score.Good==0,"Score after finish");
            report.Add("Real 15:0 win / 0:15 loss and terminal lock PASS");
            foreach(bool win in new[]{true,false}){
                t.StartLesson(G.Serve,1);
                for(int i=0;i<14;i++){t.Score.Record(true);t.Score.Record(false);}
                Assert(!t.Score.Finished&&t.FinalReport==null,"14:14 not terminal");
                PlayRound(t,win,.15f);
                FinishFeedback(t);
                Assert(t.State==VolleyballTraining.Round.Completed&&t.Score.Won==win,"15:14 / 14:15 terminal result");
                string final=t.FinalReport;
                Assert(!string.IsNullOrEmpty(final)&&final.Contains("не измерялась"),"Final report absent or misleading");
                t.AdvanceRound(2f);
                Assert(t.FinalReport==final,"Duplicate or changed final report");
                t.NextAction();
                Assert(t.FinalReport==null&&t.Score.Good==0&&t.Score.Bad==0,"Repeat retained report or score");
            }
            foreach(var lesson in new[]{G.Bump,G.Set}){
                t.StartLesson(lesson,1);
                PlayRound(t,false,0);
                Assert(t.TechniqueObservationCount==1,"Expected one new observation");
                t.StartLesson(lesson,1);
                Assert(t.TechniqueObservationCount==0&&t.FinalReport==null,"Repeat retained technique observations");
            }
            report.Add("15:14 / 14:15 and repeat isolation PASS");
            bool help=t.HelpVisible;t.ToggleHelp();Assert(t.HelpVisible!=help,"Help toggle");t.ToggleHelp();
            Assert(VolleyballTraining.ChargePower(.1f)<VolleyballTraining.ChargePower(.3f),"Charge monotonic");
            Assert(VolleyballTraining.TimingWindow(3)<VolleyballTraining.TimingWindow(1),"Timing difficulty");
            return string.Join(" | ",report);
        }finally{t.ExitLesson();player.SetSide(false);}
    }
}