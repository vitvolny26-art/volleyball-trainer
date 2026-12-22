using System;
using System.Collections.Generic;
using UnityEngine;
public static class Bump002BTest
{
    public static string Verify(){
        if(!Application.isPlaying)throw new Exception("Play Mode required");
        var g=UnityEngine.Object.FindAnyObjectByType<VolleyballGesturePreview>();
        var r=UnityEngine.Object.FindAnyObjectByType<VolleyballHandRig>();
        var player=UnityEngine.Object.FindAnyObjectByType<CourtPlayer>();
        g.StopPreview();var log=new List<string>();
        try {
            foreach(bool far in new[]{false,true}){
                player.SetSide(far);var original=Camera.main.transform.localRotation;
                g.Sample(VolleyballGesturePreview.Gesture.Bump,1.08f);
                Vector3 tr=r.BonePosition("thumb.03.R"),tl=r.BonePosition("thumb.03.L");
                float thumbs=Vector3.Distance(tr,tl),highest=float.NegativeInfinity;
                foreach(var side in new[]{"R","L"})foreach(var digit in new[]{"f_index","f_middle","f_ring","f_pinky"})
                    highest=Mathf.Max(highest,r.BonePosition(digit+".03."+side).y);
                if(thumbs<.013f||thumbs>.045f||highest>Mathf.Min(tr.y,tl.y)+.001f)throw new Exception("Grip: thumbs="+thumbs+" top finger="+highest+" thumbs y="+tr.y+"/"+tl.y);
                g.Sample(VolleyballGesturePreview.Gesture.Bump,1.20f);
                var contact=g.BumpBallCenter;float wrist=r.BonePosition("hand.R").y;
                float elbow=180;
                foreach(var side in new[]{"R","L"}){var e=r.BonePosition("forearm."+side);elbow=Mathf.Min(elbow,Vector3.Angle(r.BonePosition("upper_arm."+side)-e,r.BonePosition("hand."+side)-e));}
                if(elbow<150f)throw new Exception("Bent platform elbows "+elbow);
                foreach(float t in new[]{1.20f,1.235f,1.27f}){
                    g.Sample(VolleyballGesturePreview.Gesture.Bump,t);g.GetPlatformSkin(out var a,out var b,out var normal);
                    if(g.Phase!="FOREARM_CONTACT"||Mathf.Abs(Vector3.Distance(a,g.BumpBallCenter)-.107f)>.001f||Mathf.Abs(Vector3.Distance(b,g.BumpBallCenter)-.107f)>.001f)throw new Exception("Two-arm contact");
                    if(Vector3.Dot(normal,Vector3.up)<.90f)throw new Exception("Platform orientation");
                    foreach(var side in new[]{"R","L"})if(Vector3.Distance(r.BonePosition("hand."+side),g.BumpBallCenter)<.107f)throw new Exception("Wrist contact");
                }
                var release=g.BumpBallCenter;float dip=wrist-r.BonePosition("hand.R").y;
                if(dip<.015f||dip>.06f)throw new Exception("Cushion depth "+dip);
                g.Sample(VolleyballGesturePreview.Gesture.Bump,1.29f);var next=g.BumpBallCenter;
                if(Vector3.Distance(release,next)>.15f||Vector3.Dot(next-release,player.transform.forward)<=0||next.y<=release.y)throw new Exception("Bad release");
                g.Sample(VolleyballGesturePreview.Gesture.Bump,2.1f);var pass=g.BumpBallCenter;
                if(pass.y<2.4f||Mathf.Abs(pass.x)>.15f||Mathf.Abs(pass.z)>7f||Mathf.Abs(pass.z)<1f)throw new Exception("Pass not inside own side");
                g.StopPreview();if(Quaternion.Angle(original,Camera.main.transform.localRotation)>.01f)throw new Exception("Camera reset");
                log.Add("side="+far+" thumbs="+thumbs.ToString("F3")+" fingers below thumbs="+(Mathf.Min(tr.y,tl.y)-highest).ToString("F3")+" elbow="+elbow.ToString("F1")+" dip="+dip.ToString("F3")+" pass="+pass.ToString("F3"));
            }
            return string.Join(" | ",log);
        }finally{g.StopPreview();player.SetSide(false);}
    }
}