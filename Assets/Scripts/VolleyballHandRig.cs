using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class VolleyballHandRig : MonoBehaviour
{
    [SerializeField] Transform eyeCamera;
    [SerializeField] Vector3 rightReadyWrist = new Vector3(.20f, -.285f, .42f);
    [SerializeField] Vector3 leftReadyWrist = new Vector3(-.20f, -.285f, .42f);
    SkinnedMeshRenderer skin;
    readonly Dictionary<string, Transform> map = new Dictionary<string, Transform>();
    readonly Dictionary<Transform, (Vector3 position, Quaternion rotation)> rest = new Dictionary<Transform, (Vector3, Quaternion)>();
    public int BoneCount => map.Count;
    public struct HandPose
    {
        public Vector3 wrist, digit, palm, elbow;
        public float primaryCurl, outerCurl, thumbCurl;
        public HandPose(Vector3 wrist, Vector3 digit, Vector3 palm, Vector3 elbow, float primary=0, float outer=0, float thumb=0)
        { this.wrist=wrist;this.digit=digit;this.palm=palm;this.elbow=elbow;primaryCurl=primary;outerCurl=outer;thumbCurl=thumb; }
        public static HandPose Lerp(HandPose a, HandPose b, float t)
        {
            return new HandPose(Vector3.Lerp(a.wrist,b.wrist,t),Vector3.Slerp(a.digit.normalized,b.digit.normalized,t),Vector3.Slerp(a.palm.normalized,b.palm.normalized,t),Vector3.Lerp(a.elbow,b.elbow,t),Mathf.Lerp(a.primaryCurl,b.primaryCurl,t),Mathf.Lerp(a.outerCurl,b.outerCurl,t),Mathf.Lerp(a.thumbCurl,b.thumbCurl,t));
        }
    }
    void Awake(){if(!eyeCamera)eyeCamera=transform.parent;Bind();SetReadyPose();}
    public void Bind()
    {
        if(!eyeCamera)eyeCamera=transform.parent;skin=GetComponentInChildren<SkinnedMeshRenderer>(true);
        if(!skin)throw new InvalidOperationException("HANDS001 skinned mesh missing");
        map.Clear();rest.Clear();foreach(var b in skin.bones){if(!b)continue;map[b.name]=b;rest[b]=(b.localPosition,b.localRotation);}
    }
    void ResetRest(){if(map.Count==0)Bind();foreach(var p in rest){p.Key.localPosition=p.Value.position;p.Key.localRotation=p.Value.rotation;}}
    public void SetReadyPose(){Pose(rightReadyWrist,leftReadyWrist,new Vector3(-.11f,.28f,.95f),new Vector3(.11f,.28f,.95f));}

    // Compatibility with HANDS001. Default neutral pose uses the same thumb axis as before.
    public void Pose(Vector3 rightWrist,Vector3 leftWrist,Vector3 rightDirection,Vector3 leftDirection)
    {
        ResetRest();
        Solve("R",1f,rightWrist,rightDirection, new Vector3(-.91f,.38f,.04f),new Vector3(.43f,-1f,.04f),eyeCamera.position,eyeCamera.rotation,0,0,0);
        Solve("L",-1f,leftWrist,leftDirection,new Vector3(.91f,.38f,.04f),new Vector3(-.43f,-1f,.04f),eyeCamera.position,eyeCamera.rotation,0,0,0);
    }
    // A fixed physical eye frame keeps the body from rotating with a temporary gaze tilt.
    // Palm normals and fingertip directions independently control pronation and posture.
    public void PoseDetailed(HandPose right,HandPose left,Vector3 framePosition,Quaternion frameRotation)
    {
        ResetRest();ApplyHand("R",1f,right,framePosition,frameRotation);ApplyHand("L",-1f,left,framePosition,frameRotation);
    }
    void ApplyHand(string suffix,float side,HandPose h,Vector3 origin,Quaternion rotation)
    {
        Vector3 finger=h.digit.normalized;
        Vector3 normal=Vector3.ProjectOnPlane(h.palm,finger).normalized;
        if(normal.sqrMagnitude<.01f)normal=Vector3.ProjectOnPlane(Vector3.down,finger).normalized;
        Vector3 thumb=side>0?Vector3.Cross(normal,finger):Vector3.Cross(finger,normal);
        Solve(suffix,side,h.wrist,finger,thumb,h.elbow,origin,rotation,h.primaryCurl,h.outerCurl,h.thumbCurl);
    }
    void Solve(string suffix,float side,Vector3 wrist,Vector3 digitDirection,Vector3 thumbDirection,Vector3 elbowHint,Vector3 framePosition,Quaternion frameRotation,float primary,float outer,float thumbCurl)
    {
        Transform upper=map["upper_arm."+suffix],forearm=map["forearm."+suffix],handControl=map["hand."+suffix+".control"],hand=map["hand."+suffix];
        Transform middle=map["f_middle.03."+suffix],index=map["palm_index."+suffix],pinky=map["palm_pinky."+suffix];
        Vector3 shoulder=upper.position;float l1=Vector3.Distance(shoulder,forearm.position),l2=Vector3.Distance(forearm.position,handControl.position);
        Vector3 axisLocal=forearm.InverseTransformDirection(handControl.position-forearm.position).normalized;
        Vector3 desired=framePosition+frameRotation*wrist,delta=desired-shoulder;
        float dist=Mathf.Clamp(delta.magnitude,Mathf.Abs(l1-l2)+.005f,l1+l2-.004f);
        Vector3 axis=delta.normalized;if(axis.sqrMagnitude<.001f)axis=frameRotation*Vector3.forward;
        Vector3 target=shoulder+axis*dist;
        Vector3 bend=Vector3.ProjectOnPlane(frameRotation*elbowHint,axis).normalized;
        if(bend.sqrMagnitude<.001f)bend=frameRotation*Vector3.right*side;
        float along=(l1*l1-l2*l2+dist*dist)/(2f*dist),h=Mathf.Sqrt(Mathf.Max(0,l1*l1-along*along));Vector3 elbow=shoulder+axis*along+bend*h;
        upper.rotation=Quaternion.FromToRotation(forearm.position-shoulder,elbow-shoulder)*upper.rotation;
        forearm.rotation=Quaternion.FromToRotation(forearm.TransformDirection(axisLocal),target-forearm.position)*forearm.rotation;
        handControl.position=target;
        Vector3 currentDigit=(middle.position-hand.position).normalized,currentThumb=(index.position-pinky.position).normalized;
        Vector3 requestedDigit=frameRotation*digitDirection.normalized,requestedThumb=frameRotation*thumbDirection.normalized;
        handControl.rotation=Quaternion.LookRotation(requestedDigit,requestedThumb)*Quaternion.Inverse(Quaternion.LookRotation(currentDigit,currentThumb))*handControl.rotation;
        Vector3 palmNormal=GetPalmNormal(suffix);
        Curl(suffix,"f_index.",primary,palmNormal);Curl(suffix,"f_middle.",primary,palmNormal);
        Curl(suffix,"f_ring.",outer,palmNormal);Curl(suffix,"f_pinky.",outer,palmNormal);
        Curl(suffix,"thumb.",thumbCurl*.7f,palmNormal);
    }
    void Curl(string suffix,string prefix,float amount,Vector3 normal)
    {
        if(amount<=.001f)return;amount=Mathf.Clamp01(amount);
        for(int i=1;i<=3;i++)
        {
            string key=prefix+i.ToString("00")+"."+suffix;if(!map.TryGetValue(key,out var b))continue;
            Vector3 direction=b.up;
            if(i<3 && map.TryGetValue(prefix+(i+1).ToString("00")+"."+suffix,out var next))direction=(next.position-b.position).normalized;
            Vector3 hinge=Vector3.Cross(direction,normal);if(hinge.sqrMagnitude<.0001f)continue;
            float degrees=(i==1?52f:(i==2?68f:43f))*amount;
            b.rotation=Quaternion.AngleAxis(degrees,hinge.normalized)*b.rotation;
        }
    }
    public Vector3 BonePosition(string name){return map[name].position;}
    public Vector3 GetPalmCenter(string side){var h=map["hand."+side].position;return Vector3.LerpUnclamped(h,map["palm_middle."+side].position,1.35f);}
    public Vector3 GetPalmNormal(string side)
    {
        Vector3 d=(map["f_middle.03."+side].position-map["hand."+side].position).normalized,thumb=(map["palm_index."+side].position-map["palm_pinky."+side].position).normalized;
        return (side=="R"?Vector3.Cross(d,thumb):Vector3.Cross(thumb,d)).normalized;
    }
}

