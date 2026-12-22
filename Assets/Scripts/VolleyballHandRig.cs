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
    public void PoseDetailed(HandPose right,HandPose left,Vector3 framePosition,Quaternion frameRotation,float platformGrip=0)
    {
        ResetRest();ApplyHand("R",1f,right,framePosition,frameRotation,platformGrip);ApplyHand("L",-1f,left,framePosition,frameRotation,platformGrip);
        if(platformGrip>0){AlignPlatformThumb("R",1f,frameRotation,platformGrip);AlignPlatformThumb("L",-1f,frameRotation,platformGrip);}
    }
    void ApplyHand(string suffix,float side,HandPose h,Vector3 origin,Quaternion rotation,float platformGrip)
    {
        Vector3 finger=h.digit.normalized;
        Vector3 normal=Vector3.ProjectOnPlane(h.palm,finger).normalized;
        if(normal.sqrMagnitude<.01f)normal=Vector3.ProjectOnPlane(Vector3.down,finger).normalized;
        Vector3 thumb=side>0?Vector3.Cross(normal,finger):Vector3.Cross(finger,normal);
        Solve(suffix,side,h.wrist,finger,thumb,h.elbow,origin,rotation,h.primaryCurl,h.outerCurl,h.thumbCurl,platformGrip);
    }
    void Solve(string suffix,float side,Vector3 wrist,Vector3 digitDirection,Vector3 thumbDirection,Vector3 elbowHint,Vector3 framePosition,Quaternion frameRotation,float primary,float outer,float thumbCurl,float platformGrip=0)
    {
        Transform upper=map["upper_arm."+suffix],forearm=map["forearm."+suffix],handControl=map["hand."+suffix+".control"],hand=map["hand."+suffix];
        Transform middle=map["f_middle.03."+suffix],index=map["palm_index."+suffix],pinky=map["palm_pinky."+suffix];
        float l1=Vector3.Distance(upper.position,forearm.position),l2=Vector3.Distance(forearm.position,handControl.position);
        // Platform-only shoulder protraction/adduction, preserving measured arm lengths.
        if(platformGrip>0){var shift=frameRotation*new Vector3(-side*.055f,0,.01f)*platformGrip;var savedHand=handControl.position;upper.position+=shift;handControl.position=savedHand+shift;}
        Vector3 shoulder=upper.position;
        Vector3 innerLocal=forearm.InverseTransformDirection(GetPalmNormal(suffix));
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
        if(platformGrip>0){
            Vector3 longAxis=(target-elbow).normalized;
            Vector3 now=Vector3.ProjectOnPlane(forearm.TransformDirection(innerLocal),longAxis).normalized;
            Vector3 desiredUp=Vector3.ProjectOnPlane(frameRotation*new Vector3(0,1,.17f),longAxis).normalized;
            float roll=Mathf.Clamp(Vector3.SignedAngle(now,desiredUp,longAxis),-85,85);
            forearm.rotation=Quaternion.AngleAxis(roll*platformGrip,longAxis)*forearm.rotation;
        }
        handControl.position=target;
        Vector3 currentDigit=(middle.position-hand.position).normalized,currentThumb=(index.position-pinky.position).normalized;
        Vector3 requestedDigit=frameRotation*digitDirection.normalized,requestedThumb=frameRotation*thumbDirection.normalized;
        handControl.rotation=Quaternion.LookRotation(requestedDigit,requestedThumb)*Quaternion.Inverse(Quaternion.LookRotation(currentDigit,currentThumb))*handControl.rotation;
        Vector3 palmNormal=GetPalmNormal(suffix);
        Curl(suffix,"f_index.",primary,palmNormal,platformGrip);Curl(suffix,"f_middle.",primary,palmNormal,platformGrip);
        Curl(suffix,"f_ring.",outer,palmNormal,platformGrip);Curl(suffix,"f_pinky.",outer,palmNormal,platformGrip);
        Curl(suffix,"thumb.",thumbCurl*.7f,palmNormal);
    }
    // The safe forearm grip has the four curled fingers enclosed and the thumbs
    // side-by-side pointing away from the body, not crossed over one another.
    void AlignPlatformThumb(string suffix,float side,Quaternion frame,float amount)
    {
        Transform a=map["thumb.01."+suffix],b=map["thumb.02."+suffix],c=map["thumb.03."+suffix];
        Vector3 desired=frame*(side>0?new Vector3(.30f,.36f,.88f):new Vector3(.44f,.74f,.51f)).normalized;
        a.rotation=Quaternion.Slerp(a.rotation,Quaternion.FromToRotation(b.position-a.position,desired)*a.rotation,amount);
        Vector3 next=frame*(side>0?new Vector3(.14f,-.16f,1):new Vector3(.10f,-.16f,.99f)).normalized;
        b.rotation=Quaternion.Slerp(b.rotation,Quaternion.FromToRotation(c.position-b.position,next)*b.rotation,amount);
        // The distal thumb pad lies against the clasp instead of protruding upward.
        Vector3 flat=frame*new Vector3(.10f,-.37f,.92f).normalized;
        c.rotation=Quaternion.Slerp(c.rotation,Quaternion.FromToRotation(c.up,flat)*c.rotation,amount);
    }
    void Curl(string suffix,string prefix,float amount,Vector3 normal,float platformGrip=0)
    {
        if(amount<=.001f)return;amount=Mathf.Clamp01(amount);
        for(int i=1;i<=3;i++)
        {
            string key=prefix+i.ToString("00")+"."+suffix;if(!map.TryGetValue(key,out var b))continue;
            Vector3 direction=b.up;
            if(i<3 && map.TryGetValue(prefix+(i+1).ToString("00")+"."+suffix,out var next))direction=(next.position-b.position).normalized;
            Vector3 hinge=Vector3.Cross(direction,normal);if(hinge.sqrMagnitude<.0001f)continue;
            float ordinary=i==1?52f:(i==2?68f:43f);
            float closed=suffix=="R"?(i==1?79f:i==2?97f:64f):(i==1?70f:i==2?92f:60f);
            float degrees=Mathf.Lerp(ordinary,closed,platformGrip)*amount;
            b.rotation=Quaternion.AngleAxis(degrees,hinge.normalized)*b.rotation;
        }
    }
    // HANDS002C: independent thumb/index/middle distal pad constraints on a sphere.
    // The remaining fingers retain the relaxed hand pose, without grabbing.
    public static Vector3 SetPadRadial(string digit,float side)
    {
        if(digit=="thumb")return new Vector3(side*.018f,-.097f,-.038f).normalized;
        if(digit=="f_index")return new Vector3(side*.048f,.047f,-.083f).normalized;
        return new Vector3(side*.09f,.020f,.055f).normalized;
    }
    static float SetPadLength(string digit)=>digit=="thumb"?.011f:.012f;
    // Calibrated against the baked high-detail fingertip skin (about 10 mm from bone center).
    const float SetPadThickness=.010f;
    // Anatomically constrained forward kinematics. Unlike unconstrained IK, a
    // finger can only flex about its own hinge and modestly spread at the MCP.
    // No sideways PIP/DIP bending or backwards distal phalanx rotation.
    public void FitSetFingerPads(Vector3 center,Quaternion frame,float radius,float amount)
    {
        if(amount<=0)return;
        foreach(string side in new[]{"R","L"}){
            float sign=side=="R"?1f:-1f;
            GetPalmFrame(side,out _,out Vector3 palm);
            foreach(string digit in new[]{"thumb","f_index","f_middle"}){
                Transform a=map[digit+".01."+side],b=map[digit+".02."+side],c=map[digit+".03."+side];
                Vector3 target=center+frame*SetPadRadial(digit,sign)*radius;
                // The straight index is one edge of the triangle; no curling at the last two joints.
                if(digit=="f_index"){Vector3 straight=(b.position-a.position).normalized;b.rotation=Quaternion.FromToRotation(c.position-b.position,straight)*b.rotation;c.rotation=Quaternion.FromToRotation(c.up,straight)*c.rotation;}
                Vector3 root=a.position,d1=b.position-root,d2=c.position-b.position,d3=c.up.normalized;
                Quaternion ar=a.rotation,br=b.rotation,cr=c.rotation;
                Vector3 Hinge(Vector3 d){var h=Vector3.Cross(d.normalized,palm);return h.sqrMagnitude>.0001f?h.normalized:frame*Vector3.right;}
                Vector3 h1=Hinge(d1),h2=Hinge(d2),h3=Hinge(d3);
                bool thumb=digit=="thumb";
                bool index=digit=="f_index";float spreadMax=thumb?34f:index?28f:19f;
                float[] lo={-spreadMax,-8f,0f,0f};
                float[] hi={spreadMax,thumb?40f:index?25f:35f,thumb?36f:index?2f:34f,thumb?23f:index?2f:24f};
                float[] v={0f,4f,index?0f:5f,index?0f:3f};
                void Evaluate(float[] q,out Quaternion qa,out Quaternion qb,out Quaternion qc,out Vector3 pad)
                {
                    Quaternion spread=Quaternion.AngleAxis(q[0],palm);
                    qa=Quaternion.AngleAxis(q[1],spread*h1)*spread;
                    qb=Quaternion.AngleAxis(q[2],qa*h2);
                    qc=Quaternion.AngleAxis(q[3],qb*qa*h3);
                    Vector3 end=root+qa*d1+qb*qa*d2;
                    Vector3 axis=qc*qb*qa*d3;
                    Vector3 mid=end+axis*SetPadLength(digit);
                    Vector3 inward=Vector3.ProjectOnPlane(center-mid,axis).normalized;
                    pad=mid+inward*SetPadThickness;
                }
                float Score(float[] q)
                {
                    Evaluate(q,out _,out _,out _,out Vector3 p);
                    float gap=Vector3.Distance(p,center)-radius;
                    float error=gap*gap*(gap<0?9f:5f)+.22f*(p-target).sqrMagnitude;
                    // Prefer a softly curved, low-strain pose instead of a forced target.
                    float penalty=(q[0]*q[0]*.15f+q[1]*q[1]*.08f+q[2]*q[2]*.08f+q[3]*q[3]*.10f)*.000000025f;
                    return error+penalty;
                }
                float best=Score(v);
                foreach(float step in new[]{18f,9f,4.5f,2.25f,1.125f})
                for(int pass=0;pass<2;pass++)
                for(int i=0;i<4;i++){
                    float original=v[i],selected=original;
                    foreach(float direction in new[]{-1f,1f}){
                        v[i]=Mathf.Clamp(original+direction*step,lo[i],hi[i]);
                        float score=Score(v);if(score<best){best=score;selected=v[i];}
                    }
                    v[i]=selected;
                }
                for(int i=0;i<4;i++)v[i]*=amount;
                Evaluate(v,out Quaternion ca,out Quaternion cb,out Quaternion cc,out _);
                a.rotation=ca*ar;b.rotation=cb*ca*br;c.rotation=cc*cb*ca*cr;
            }
        }
    }
    // Snapshot one hand-local finger shape. Wrist and arm motion no longer
    // refits each digit while the incoming ball moves toward the triangle.
    readonly Dictionary<Transform,Quaternion> setTriangle=new Dictionary<Transform,Quaternion>();
    Vector3 setCenterR,setCenterL;
    public void CaptureSetTriangle(Vector3 center)
    {
        setTriangle.Clear();
        foreach(string side in new[]{"R","L"})foreach(string digit in new[]{"thumb","f_index","f_middle","f_ring","f_pinky"})
            for(int j=1;j<=3;j++){var b=map[digit+".0"+j+"."+side];setTriangle[b]=b.localRotation;}
        setCenterR=map["hand.R.control"].InverseTransformPoint(center);
        setCenterL=map["hand.L.control"].InverseTransformPoint(center);
    }
    public void ApplySetTriangle(float weight)
    {
        foreach(var kv in setTriangle)kv.Key.localRotation=Quaternion.Slerp(kv.Key.localRotation,kv.Value,weight);
    }
    public Vector3 SetTriangleCenter(string side)=>map["hand."+side+".control"].TransformPoint(side=="R"?setCenterR:setCenterL);
    public Quaternion FingerLocalRotation(string bone)=>map[bone].localRotation;
    // Diagnostic anatomical pad location (bone-based thickness estimate, not a sensor).
    public Vector3 GetSetPad(string side,string digit,Vector3 center)
    {
        var c=map[digit+".03."+side];Vector3 axis=c.up.normalized;
        Vector3 mid=c.position+axis*SetPadLength(digit);
        Vector3 inward=Vector3.ProjectOnPlane(center-mid,axis).normalized;
        return mid+inward*SetPadThickness;
    }
    public Vector3 BonePosition(string name){return map[name].position;}
    // Anatomical palm frame: center between wrist and knuckles, never fingertip bones.
    public void GetPalmFrame(string side,out Vector3 center,out Vector3 normal)
    {
        Vector3 wrist=map["hand."+side].position;
        Vector3 knuckle=map["f_middle.01."+side].position;
        Vector3 digit=(knuckle-wrist).normalized;
        Vector3 across=(map["f_index.01."+side].position-map["f_pinky.01."+side].position).normalized;
        center=Vector3.Lerp(wrist,knuckle,.53f);
        normal=(side=="R"?Vector3.Cross(digit,across):Vector3.Cross(across,digit)).normalized;
    }
    // Sample the actual skin triangle along the central palm normal, rather than a finger or bone.
    // Called at the fixed release/contact keyframes only; no per-frame mesh allocation.
    public float MeasurePalmSkinOffset(string side)
    {
        GetPalmFrame(side,out Vector3 center,out Vector3 normal);
        return MeasureSkinOffset(center,normal);
    }
    public float MeasureSkinOffset(Vector3 center,Vector3 normal)
    {
        Mesh mesh=new Mesh();
        try {
            skin.BakeMesh(mesh);
            Vector3[] v=mesh.vertices;int[] tri=mesh.triangles;
            // Imported FBX scale is already reflected in baked vertices.
            Matrix4x4 toWorld=Matrix4x4.TRS(skin.transform.position,skin.transform.rotation,Vector3.one);
            Vector3 origin=center+normal*.065f, direction=-normal;
            float best=float.PositiveInfinity;
            for(int i=0;i<tri.Length;i+=3){
                Vector3 a=toWorld.MultiplyPoint3x4(v[tri[i]]);
                Vector3 e1=toWorld.MultiplyPoint3x4(v[tri[i+1]])-a;
                Vector3 e2=toWorld.MultiplyPoint3x4(v[tri[i+2]])-a;
                Vector3 h=Vector3.Cross(direction,e2);float det=Vector3.Dot(e1,h);
                if(Mathf.Abs(det)<1e-8f)continue;
                float inv=1/det;Vector3 q=origin-a;
                float u=Vector3.Dot(q,h)*inv;if(u<0||u>1)continue;
                Vector3 k=Vector3.Cross(q,e1);
                float w=Vector3.Dot(direction,k)*inv;if(w<0||u+w>1)continue;
                float d=Vector3.Dot(e2,k)*inv;if(d>=0&&d<best)best=d;
            }
            if(float.IsInfinity(best)||best>.09f)throw new InvalidOperationException("Skin surface not found");
            return .065f-best;
        } finally { Destroy(mesh); }
    }
    public Vector3 GetPalmSkinPoint(string side,float offset,out Vector3 normal)
    {
        GetPalmFrame(side,out Vector3 center,out normal);return center+normal*offset;
    }
    public Vector3 GetPalmCenter(string side){var h=map["hand."+side].position;return Vector3.LerpUnclamped(h,map["palm_middle."+side].position,1.35f);}
    public Vector3 GetPalmNormal(string side)
    {
        Vector3 d=(map["f_middle.03."+side].position-map["hand."+side].position).normalized,thumb=(map["palm_index."+side].position-map["palm_pinky."+side].position).normalized;
        return (side=="R"?Vector3.Cross(d,thumb):Vector3.Cross(thumb,d)).normalized;
    }
}

