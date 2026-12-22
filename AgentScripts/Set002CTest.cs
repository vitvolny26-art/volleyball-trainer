using System;
using System.Collections.Generic;
using UnityEngine;
public static class Set002CTest{
 public static string Verify(){
 if(!Application.isPlaying)throw new Exception("Play Mode required");
 var g=UnityEngine.Object.FindAnyObjectByType<VolleyballGesturePreview>();
 var r=UnityEngine.Object.FindAnyObjectByType<VolleyballHandRig>();
 var player=UnityEngine.Object.FindAnyObjectByType<CourtPlayer>();
 g.StopPreview();var log=new List<string>();
 try{
  foreach(bool far in new[]{false,true}){
   player.SetSide(far);var before=Camera.main.transform.localRotation;
   g.Sample(VolleyballGesturePreview.Gesture.Set,.75f);
   var locked=new Dictionary<string,Quaternion>();
   foreach(string side in new[]{"R","L"})foreach(string digit in new[]{"thumb","f_index","f_middle","f_ring","f_pinky"})
    for(int j=1;j<=3;j++){string key=digit+".0"+j+"."+side;locked[key]=r.FingerLocalRotation(key);}
   float drift=0,indexAngle=180;
   foreach(float t in new[]{.97f,1.12f,1.24f,1.25f,1.275f,1.32f,1.33f,1.47f}){
    g.Sample(VolleyballGesturePreview.Gesture.Set,t);
    foreach(var kv in locked)drift=Mathf.Max(drift,Quaternion.Angle(kv.Value,r.FingerLocalRotation(kv.Key)));
    foreach(string side in new[]{"R","L"}){
      var a=r.BonePosition("f_index.01."+side);var b=r.BonePosition("f_index.02."+side);var c=r.BonePosition("f_index.03."+side);
      indexAngle=Mathf.Min(indexAngle,Vector3.Angle(a-b,c-b));
    }
   }
   if(drift>.15f||indexAngle<175f)throw new Exception("Triangle changed or index bent: "+drift+" / "+indexAngle);
   g.Sample(VolleyballGesturePreview.Gesture.Set,.97f);if(g.Phase!="TRIANGLE")throw new Exception("Triangle");
   float lo=999,hi=0,surfLo=999,surfHi=0,jointMin=180;Vector3 first=default,release=default,backNormal=default,releaseNormal=default;
   foreach(float t in new[]{1.25f,1.275f,1.30f,1.32f}){
    g.Sample(VolleyballGesturePreview.Gesture.Set,t);var ball=g.SetBallCenter;if(g.Phase!="FINGERTIP_SET")throw new Exception("Contact phase");
    if(t==1.25f)first=ball;if(t==1.32f)release=ball;
    foreach(string side in new[]{"R","L"}){
     r.GetPalmFrame(side,out var palm,out var normal);
     if(Vector3.Distance(palm,ball)<.135f)throw new Exception("Palm strike");
     if(side=="R"&&t==1.275f)backNormal=normal;if(side=="R"&&t==1.32f)releaseNormal=normal;
     foreach(string digit in new[]{"thumb","f_index","f_middle"}){
      var pad=r.GetSetPad(side,digit,ball);float dist=Vector3.Distance(pad,ball);lo=Mathf.Min(lo,dist);hi=Mathf.Max(hi,dist);
      var a=r.BonePosition(digit+".01."+side);var b=r.BonePosition(digit+".02."+side);var c=r.BonePosition(digit+".03."+side);
      jointMin=Mathf.Min(jointMin,Vector3.Angle(a-b,c-b));
      if(t==1.25f||t==1.32f){
        var direction=(ball-pad).normalized;float off=r.MeasureSkinOffset(pad,direction);float skin=Vector3.Distance(pad+direction*off,ball);
        surfLo=Mathf.Min(surfLo,skin);surfHi=Mathf.Max(surfHi,skin);
      }
     }
    }
   }
   if(lo<.102f||hi>.112f||surfLo<.101f||surfHi>.114f||jointMin<125f)throw new Exception("Pad/joint geometry "+lo+"/"+hi+" surface "+surfLo+"/"+surfHi+" min angle "+jointMin);
   float swing=Vector3.Angle(backNormal,releaseNormal);
   if(swing<8f||release.y<=first.y)throw new Exception("Wrist impulse "+swing);
   g.Sample(VolleyballGesturePreview.Gesture.Set,1.33f);var next=g.SetBallCenter;if(g.Phase!="SET_RELEASED"||Vector3.Dot(next-release,player.transform.forward)<=0||next.y<=release.y||Vector3.Distance(release,next)>.09f)throw new Exception("Release trajectory");
   g.StopPreview();if(Quaternion.Angle(before,Camera.main.transform.localRotation)>.01f)throw new Exception("Camera reset");
   log.Add("side="+far+" pads="+lo.ToString("F3")+"/"+hi.ToString("F3")+" skin="+surfLo.ToString("F3")+"/"+surfHi.ToString("F3")+" min finger angle="+jointMin.ToString("F1")+" wrist flex="+swing.ToString("F1")+" lock drift="+drift.ToString("F3")+" index angle="+indexAngle.ToString("F1"));
  }return string.Join(" | ",log);
 }finally{g.StopPreview();player.SetSide(false);}
 }
}