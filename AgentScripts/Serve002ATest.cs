using System;
using System.Collections.Generic;
using UnityEngine;
public static class Serve002ATest
{
    public static string Verify()
    {
        if(!Application.isPlaying)throw new InvalidOperationException("Run in Play Mode");
        var g=UnityEngine.Object.FindAnyObjectByType<VolleyballGesturePreview>();
        var r=UnityEngine.Object.FindAnyObjectByType<VolleyballHandRig>();
        var player=UnityEngine.Object.FindAnyObjectByType<CourtPlayer>();
        g.StopPreview();
        var results=new List<string>();
        try {
            foreach(bool far in new[]{false,true}){
                player.SetSide(far);var initial=Camera.main.transform.localRotation;
                g.Sample(VolleyballGesturePreview.Gesture.Serve,1.73f);
                var b=g.ServeBallCenter;var p=r.GetPalmSkinPoint("R",g.ServeRightSkinOffset,out Vector3 n);
                float dist=Vector3.Distance(p,b);
                Vector3 strikeNormal=n;
                float elbow=Vector3.Angle(r.BonePosition("upper_arm.R")-r.BonePosition("forearm.R"),r.BonePosition("hand.R.control")-r.BonePosition("forearm.R"));
                float tip=999;
                foreach(var digit in new[]{"f_index.03.R","f_middle.03.R","f_ring.03.R","f_pinky.03.R"})tip=Mathf.Min(tip,Vector3.Distance(b,r.BonePosition(digit)));
                if(Mathf.Abs(dist-.107f)>.001f||elbow<155f||tip<.107f)throw new Exception("Contact failure");
                g.Sample(VolleyballGesturePreview.Gesture.Serve,1.72f);
                p=r.GetPalmSkinPoint("R",g.ServeRightSkinOffset,out n);
                if(Vector3.Distance(p,g.ServeBallCenter)<.107f)throw new Exception("Early contact");
                // Verify tangent contact throughout the accentuated impact, then a clean separation.
                foreach(float t in new[]{1.745f,1.76f,1.78f,1.80f}){
                    g.Sample(VolleyballGesturePreview.Gesture.Serve,t);
                    p=r.GetPalmSkinPoint("R",g.ServeRightSkinOffset,out n);
                    if(g.Phase!="PALM_STRIKE"||Mathf.Abs(Vector3.Distance(p,g.ServeBallCenter)-.107f)>.001f)
                        throw new Exception("Contact not continuous: "+t);
                }
                var release=g.ServeBallCenter;
                float flex=Vector3.Angle(strikeNormal,n);
                float carry=Vector3.Dot(release-b,player.transform.forward);
                if(flex<10f||flex>25f||n.y>=strikeNormal.y||carry<.025f)throw new Exception("Wrong wrist flex/carry");
                g.Sample(VolleyballGesturePreview.Gesture.Serve,1.801f);
                p=r.GetPalmSkinPoint("R",g.ServeRightSkinOffset,out n);
                float gap=Vector3.Distance(p,g.ServeBallCenter);
                if(g.Phase!="BALL_RELEASED"||gap<=.107f||Vector3.Distance(release,g.ServeBallCenter)>.02f)throw new Exception("Release discontinuity");
                g.Sample(VolleyballGesturePreview.Gesture.Serve,2.49f);var net=g.ServeBallCenter;
                g.Sample(VolleyballGesturePreview.Gesture.Serve,3.35f);var end=g.ServeBallCenter;
                if(net.y-.107f<2.43f||Mathf.Abs(end.z)>8f||Mathf.Abs(end.x)>4f||Mathf.Abs(end.y-.107f)>.002f)throw new Exception("Trajectory failed "+net+" / "+end);
                g.StopPreview();
                if(Quaternion.Angle(initial,Camera.main.transform.localRotation)>.01f)throw new Exception("Camera reset");
                results.Add("side="+far+" palm="+dist.ToString("F3")+" elbow="+elbow.ToString("F1")+" minFingerDist="+tip.ToString("F3")+" contactMs=70 flexDeg="+flex.ToString("F1")+" carryM="+carry.ToString("F3")+" releaseDist="+gap.ToString("F3")+" netSample="+net.ToString("F3")+" land="+end.ToString("F3"));
            }
            player.SetSide(false);
            g.Sample(VolleyballGesturePreview.Gesture.Set,1.25f);if(g.Phase!="FINGERTIP_SET")throw new Exception("Set regression");
            g.Sample(VolleyballGesturePreview.Gesture.Bump,1.20f);if(g.Phase!="FOREARM_CONTACT")throw new Exception("Bump regression");
            return string.Join(" | ",results)+" | Set+Bump PASS";
        } finally {g.StopPreview();player.SetSide(false);}
    }
}