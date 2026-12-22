using System.Collections.Generic;
using UnityEngine;

// A skinned CC0 opponent, posed through its own skeleton, not a second first-person rig.
public sealed class TrainingOpponent : MonoBehaviour
{
    [SerializeField] Transform model;
    [SerializeField] float modelForwardSign=1;
    readonly Dictionary<string,Transform> bone=new Dictionary<string,Transform>();
    readonly Dictionary<Transform,Quaternion> rest=new Dictionary<Transform,Quaternion>();
    bool initialized;
    public void Configure(Transform value,float forwardSign){model=value;modelForwardSign=forwardSign;Bind();}
    void Bind(){
        if(initialized||!model)return;bone.Clear();rest.Clear();
        foreach(var b in model.GetComponentsInChildren<Transform>(true)){bone[b.name]=b;rest[b]=b.localRotation;}
        initialized=bone.ContainsKey("UpperArm.R")&&bone.ContainsKey("LowerArm.R")&&bone.ContainsKey("Palm.R")&&bone.ContainsKey("UpperArm.L")&&bone.ContainsKey("LowerArm.L")&&bone.ContainsKey("Palm.L");
    }
    public void Show(bool visible,bool far)
    {
        if(!visible){gameObject.SetActive(false);return;}
        gameObject.SetActive(true);transform.position=new Vector3(0,.01f,far?-8.9f:8.9f);
        transform.rotation=Quaternion.LookRotation(Vector3.forward*(far?1f:-1f)*modelForwardSign,Vector3.up);Bind();Pose(0);
    }
    Vector3 Front=>transform.forward*modelForwardSign;
    Vector3 Side=>Vector3.Cross(Vector3.up,Front).normalized;
    public Vector3 LeftPalm=>initialized?bone["Palm.L"].position+Vector3.up*.085f+Front*.035f:transform.position+Vector3.up*1.35f;
    public Vector3 RightPalm=>initialized?bone["Palm.R"].position+Front*.10f:transform.position+Vector3.up*2.17f+Front*.1f;
    static float Smooth(float a,float b,float x)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));
    Vector3 W(Vector3 p)=>transform.position+Side*p.x+Vector3.up*p.y+Front*p.z;
    public void Pose(float time){
        Bind();if(!initialized)return;
        foreach(var p in rest)p.Key.localRotation=p.Value;
        // Calm stance, left hand holds and tosses; right arm cocks then contacts open-handed overhead.
        Vector3 lHold=new Vector3(-.14f,1.12f,.37f),lUp=new Vector3(-.10f,1.80f,.28f),lDown=new Vector3(-.28f,1.03f,.20f);
        Vector3 rReady=new Vector3(.28f,1.12f,.18f),rCock=new Vector3(.32f,1.85f,-.15f),rHit=new Vector3(.15f,2.13f,.19f),rFollow=new Vector3(.18f,1.54f,.52f);
        Vector3 left=time<.30f?lHold:time<.58f?Vector3.Lerp(lHold,lUp,Smooth(.30f,.58f,time)):Vector3.Lerp(lUp,lDown,Smooth(.58f,.78f,time));
        Vector3 right=time<.6f?Vector3.Lerp(rReady,rCock,Smooth(.15f,.60f,time)):time<.85f?Vector3.Lerp(rCock,rHit,Smooth(.60f,.85f,time)):Vector3.Lerp(rHit,rFollow,Smooth(.85f,1.07f,time));
        Arm("L",W(left),Side*-.5f-Vector3.up*.8f-Front*.15f);
        Arm("R",W(right),Side*.75f-Vector3.up*.6f-Front*.25f);
        OrientPalm("R",Vector3.Slerp(Vector3.up,Front,Smooth(.85f,1.08f,time)),-Side,Smooth(.45f,.85f,time));
        OrientPalm("L",Front,-Side,1f-Smooth(.58f,.78f,time));
    }
    void OrientPalm(string side,Vector3 direction,Vector3 thumb,float blend){
        if(!bone.TryGetValue("MiddleHand."+side,out Transform fingers)||!bone.TryGetValue("Thumb1."+side,out Transform t))return;
        var palm=bone["Palm."+side];Vector3 d=fingers.position-palm.position,axis=t.position-palm.position;
        if(d.sqrMagnitude<.000001f||axis.sqrMagnitude<.000001f)return;
        Quaternion desired=Quaternion.LookRotation(direction,thumb)*Quaternion.Inverse(Quaternion.LookRotation(d,axis))*palm.rotation;
        palm.rotation=Quaternion.Slerp(palm.rotation,desired,blend);
    }
    void Arm(string side,Vector3 destination,Vector3 bendHint){
        var upper=bone["UpperArm."+side];var fore=bone["LowerArm."+side];var palm=bone["Palm."+side];
        Vector3 shoulder=upper.position,delta=destination-shoulder,axis=delta.normalized;
        float a=Vector3.Distance(upper.position,fore.position),b=Vector3.Distance(fore.position,palm.position);
        float distance=Mathf.Clamp(delta.magnitude,Mathf.Abs(a-b)+.006f,a+b-.006f);
        Vector3 end=shoulder+axis*distance,bend=Vector3.ProjectOnPlane(bendHint,axis).normalized;
        float along=(a*a-b*b+distance*distance)/(2*distance),h=Mathf.Sqrt(Mathf.Max(0,a*a-along*along));Vector3 elbow=shoulder+axis*along+bend*h;
        upper.rotation=Quaternion.FromToRotation(fore.position-shoulder,elbow-shoulder)*upper.rotation;
        fore.rotation=Quaternion.FromToRotation(palm.position-fore.position,end-fore.position)*fore.rotation;
    }
}