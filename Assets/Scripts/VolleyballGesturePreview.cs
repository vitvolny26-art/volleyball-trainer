using UnityEngine;
using UnityEngine.InputSystem;
using H=VolleyballHandRig.HandPose;

[DisallowMultipleComponent]
public sealed class VolleyballGesturePreview : MonoBehaviour
{
    public enum Gesture { Serve=1, Set=2, Bump=3, Attack=4 }
    [SerializeField] VolleyballHandRig rig;
    [SerializeField] Transform ball;
    [SerializeField] Transform eyes;
    const float Radius=.107f;
    Vector3 basePosition,bodyPosition,anchorOffset;
    Quaternion baseRotation,bodyRotation,baseLocalRotation,anchorRotation;
    Vector3 serveRelease,serveContact,serveExit,setContact,bumpContact,serveTossVelocity,serveFlightVelocity;
    float serveLeftSkin,serveRightSkin,serveLandTime;
    float bumpSkinR,bumpSkinL;Vector3 bumpExit,bumpIncomingStart,bumpIncomingVelocity;
    const float BumpHit=1.20f,BumpRelease=1.27f;
    const float SetHit=1.25f,SetRelease=1.32f;Vector3 setExit,setIncomingVelocity;H setReleasePoseR,setReleasePoseL;
    public Vector3 SetBallCenter=>ball.position;
    public Vector3 BumpBallCenter=>ball.position;
    const float TossRelease=1.30f, PalmStrike=1.73f, PalmRelease=1.80f;
    public float ServeLeftSkinOffset=>serveLeftSkin; public float ServeRightSkinOffset=>serveRightSkin;
    public Vector3 ServeBallCenter=>ball.position;
    Gesture mode;
    float elapsed;
    bool active,paused,manualTraining;
    public bool TrainingOwnsInput{get;set;}
    public static float TrainingHit(Gesture g)=>g==Gesture.Serve?PalmStrike:g==Gesture.Set?SetHit:g==Gesture.Attack?1.65f:BumpHit;
    public static float TrainingRelease(Gesture g)=>g==Gesture.Serve?PalmRelease:g==Gesture.Set?SetRelease:g==Gesture.Attack?1.73f:BumpRelease;
    public Vector3 TrainingContact=>basePosition+baseRotation*(mode==Gesture.Serve?serveContact:mode==Gesture.Set?setContact:bumpContact);
    public Vector3 TrainingExit=>basePosition+baseRotation*(mode==Gesture.Serve?serveExit:mode==Gesture.Set?setExit:bumpExit);
    public Transform TrainingBall=>ball;
    public Gesture Current => mode;
    public float Elapsed => elapsed;
    public bool Active => active;
    public string Phase {get;private set;}="READY";

    static H RightReady=>new H(new Vector3(.23f,-.21f,.43f),new Vector3(-.11f,.28f,.95f),new Vector3(-.20f,-.96f,.12f),new Vector3(.43f,-1,.04f));
    static H LeftReady=>new H(new Vector3(-.23f,-.21f,.43f),new Vector3(.11f,.28f,.95f),new Vector3(.20f,-.96f,.12f),new Vector3(-.43f,-1,.04f));
    // HANDS002A: right-handed standing float serve. Coordinates in horizontal body frame.
    static H ServeHoldLeft=>new H(new Vector3(-.06f,-.27f,.40f),new Vector3(.20f,.02f,1),Vector3.up,new Vector3(-.55f,-1,0),.08f,.1f,.04f);
    static H ServeLiftLeft=>new H(new Vector3(.095f,-.035f,.325f),new Vector3(.1f,.08f,1),Vector3.up,new Vector3(-.65f,-.8f,.2f),0,0,0);
    static H ServeCockRight=>new H(new Vector3(.32f,.11f,-.055f),new Vector3(.02f,.97f,.18f),new Vector3(.0f,-.18f,.98f),new Vector3(1,.22f,-.65f),0,0,0);
    static H ServeDriveRight=>new H(new Vector3(.265f,.155f,.075f),new Vector3(-.05f,.98f,-.18f),new Vector3(.02f,.18f,.98f),new Vector3(.83f,.10f,-.5f),0,0,0);
    static H ServeStrikeRight=>new H(new Vector3(.195f,.225f,.205f),new Vector3(-.025f,.98f,-.20f),new Vector3(0,.20f,.98f),new Vector3(.75f,-.45f,-.2f),0,0,0);
    // A brief, deliberately visible impact phase: wrist flexes forward before separation.
    static H ServeContactEndRight=>new H(new Vector3(.195f,.26f,.255f),new Vector3(-.025f,.999f,.035f),new Vector3(0,-.035f,.999f),new Vector3(.75f,-.45f,-.2f),0,0,0);
    static H ServeFollowRight=>new H(new Vector3(.16f,.12f,.33f),new Vector3(-.10f,.76f,.64f),new Vector3(.02f,-.64f,.76f),new Vector3(.4f,-1,0),0,0,0);
    // Wrist-bent overhead window: symmetrical open bowl above and in front of forehead.
    static H SetR=>new H(new Vector3(.135f,.145f,.265f),new Vector3(-.10f,.93f,.10f),new Vector3(-.50f,.85f,.55f),new Vector3(1,-.28f,0),.10f,.29f,.05f);
    static H SetL=>new H(new Vector3(-.135f,.145f,.265f),new Vector3(.10f,.93f,.10f),new Vector3(.50f,.85f,.55f),new Vector3(-1,-.28f,0),.10f,.29f,.05f);
    static H SetCushionR=>new H(new Vector3(.135f,.137f,.262f),new Vector3(-.10f,.92f,-.10f),new Vector3(-.50f,.93f,.35f),new Vector3(1,-.28f,0),.12f,.31f,.05f);
    static H SetCushionL=>new H(new Vector3(-.135f,.137f,.262f),new Vector3(.10f,.92f,-.10f),new Vector3(.50f,.93f,.35f),new Vector3(-1,-.28f,0),.12f,.31f,.05f);
    static H SetReleaseR=>new H(new Vector3(.125f,.180f,.275f),new Vector3(0f,.89f,.22f),new Vector3(-.50f,.69f,.76f),new Vector3(1,-.28f,0),.10f,.24f,.05f);
    static H SetReleaseL=>new H(new Vector3(-.125f,.180f,.275f),new Vector3(0f,.89f,.22f),new Vector3(.50f,.69f,.76f),new Vector3(-1,-.28f,0),.10f,.24f,.05f);
    static H SetOutR=>new H(new Vector3(.135f,.205f,.30f),new Vector3(-.19f,.86f,.47f),new Vector3(-.51f,.34f,.79f),new Vector3(.8f,-.35f,.2f),0,.10f,0);
    static H SetOutL=>new H(new Vector3(-.135f,.205f,.30f),new Vector3(.19f,.86f,.47f),new Vector3(.51f,.34f,.79f),new Vector3(-.8f,-.35f,.2f),0,.10f,0);
    // Strong-serve receive: one closed fist is enclosed by the other hand.
    // Thumbs are parallel; the forearms create a single broad, angled surface.
    // Overlapping palm-in-palm grip: right palm rests in the left, the four
    // fingers are folded together underneath, with just the thumbs paired on top.
    static H BumpR=>new H(new Vector3(.021f,-.375f,.492f),new Vector3(-.25f,-.09f,.965f),new Vector3(-.20f,-.98f,0),new Vector3(-1,-.30f,.08f),.69f,.73f,0);
    static H BumpL=>new H(new Vector3(-.028f,-.390f,.495f),new Vector3(.31f,-.35f,.884f),new Vector3(.66f,.75f,0),new Vector3(1,-.30f,.08f),1f,.96f,0);
    static H BumpDownR=>new H(new Vector3(.021f,-.404f,.477f),new Vector3(-.25f,-.09f,.965f),new Vector3(-.20f,-.98f,0),new Vector3(-1,-.30f,.08f),.69f,.73f,0);
    static H BumpDownL=>new H(new Vector3(-.028f,-.419f,.480f),new Vector3(.31f,-.35f,.884f),new Vector3(.66f,.75f,0),new Vector3(1,-.30f,.08f),1f,.96f,0);
    static H BumpOutR=>new H(new Vector3(.021f,-.333f,.502f),new Vector3(-.25f,-.03f,.968f),new Vector3(-.20f,-.98f,0),new Vector3(-1,-.30f,.08f),.69f,.73f,0);
    static H BumpOutL=>new H(new Vector3(-.028f,-.348f,.505f),new Vector3(.31f,-.28f,.909f),new Vector3(.66f,.75f,0),new Vector3(1,-.30f,.08f),1f,.96f,0);
    public void Configure(VolleyballHandRig handRig,Transform eye,Transform previewBall){rig=handRig;eyes=eye;ball=previewBall;}
    void Awake(){if(ball)ball.gameObject.SetActive(false);}
    void Update()
    {
        var k=Keyboard.current;if(k==null)return;
        if(TrainingOwnsInput){if(!manualTraining&&active){if(k.escapeKey.wasPressedThisFrame)StopPreview();if(k.spaceKey.wasPressedThisFrame)paused=!paused;}return;}
        if(k.digit1Key.wasPressedThisFrame||k.numpad1Key.wasPressedThisFrame)Play(Gesture.Serve);
        if(k.digit2Key.wasPressedThisFrame||k.numpad2Key.wasPressedThisFrame)Play(Gesture.Set);
        if(k.digit3Key.wasPressedThisFrame||k.numpad3Key.wasPressedThisFrame)Play(Gesture.Bump);
        if(k.digit4Key.wasPressedThisFrame||k.numpad4Key.wasPressedThisFrame)Play(Gesture.Attack);
        if(k.escapeKey.wasPressedThisFrame&&active)StopPreview();
        if(k.spaceKey.wasPressedThisFrame&&active)paused=!paused;
    }
    void LateUpdate()
    {
        if(!active||manualTraining)return;
        // The user can leave a preview at any time using their normal movement.
        if(Vector3.Distance(transform.position,bodyPosition)>.16f||Quaternion.Angle(transform.rotation,bodyRotation)>5f){StopPreview();return;}
        if(!paused)elapsed+=Time.deltaTime;
        ApplySample(elapsed);
        if(elapsed>Duration(mode)+.02f)StopPreview();
    }
    public void Play(Gesture gesture){manualTraining=false;Begin(gesture);paused=false;elapsed=0;}
    public void BeginTraining(Gesture gesture){if(active)StopPreview();manualTraining=true;Begin(gesture);paused=true;}
    public void AdvanceTraining(float seconds){if(!manualTraining||!active)return;basePosition=eyes.position;baseRotation=transform.rotation;elapsed=Mathf.Clamp(seconds,0,Duration(mode));ApplySample(elapsed);}
    public void SetTrainingBall(Vector3 position,Quaternion rotation){if(!ball)return;ball.gameObject.SetActive(true);ball.SetPositionAndRotation(position,rotation);}
    public void HideTrainingBall(){if(ball)ball.gameObject.SetActive(false);}
    // Deterministic timeline sample for lesson previews and later scrubbing.
    public void Sample(Gesture gesture,float seconds){manualTraining=false;Begin(gesture);paused=true;elapsed=Mathf.Clamp(seconds,0,Duration(gesture));ApplySample(elapsed);}
    public void StopPreview()
    {
        if(!active)return;active=false;paused=false;if(!manualTraining)eyes.localRotation=baseLocalRotation;manualTraining=false;
        rig.transform.localPosition=anchorOffset;rig.transform.localRotation=anchorRotation;rig.SetReadyPose();ball.gameObject.SetActive(false);Phase="READY";
    }
    void OnDisable(){if(active&&rig&&eyes&&ball)StopPreview();}
    void Begin(Gesture gesture)
    {
        if(active)StopPreview();mode=gesture;active=true;paused=true;bodyPosition=transform.position;bodyRotation=transform.rotation;
        basePosition=eyes.position;baseRotation=transform.rotation;baseLocalRotation=eyes.localRotation;anchorOffset=rig.transform.localPosition;anchorRotation=rig.transform.localRotation;
        ball.gameObject.SetActive(true);
        if(gesture==Gesture.Serve){
            ApplyPose(ServeCockRight,ServeLiftLeft,0);
            serveLeftSkin=rig.MeasurePalmSkinOffset("L");
            serveRelease=ToFrame(rig.GetPalmSkinPoint("L",serveLeftSkin,out Vector3 leftNormal)+leftNormal*Radius);
            ApplyPose(ServeStrikeRight,LeftReady,0);
            serveRightSkin=rig.MeasurePalmSkinOffset("R");
            serveContact=ToFrame(rig.GetPalmSkinPoint("R",serveRightSkin,out Vector3 rightNormal)+rightNormal*Radius);
            float dt=PalmStrike-TossRelease;
            // Toss is a free ballistic flight after the left hand releases it.
            serveTossVelocity=(serveContact-serveRelease-new Vector3(0,-4.905f*dt*dt,0))/dt;
            // Rigid open palm directs central impulse; choose a plausible deep float serve.
            Vector3 n=Quaternion.Inverse(baseRotation)*rightNormal;
            serveFlightVelocity=n*13.0f+Vector3.up*1.25f;
            ApplyPose(ServeContactEndRight,LeftReady,0);
            serveExit=ToFrame(rig.GetPalmSkinPoint("R",serveRightSkin,out Vector3 exitNormal)+exitNormal*Radius);
            float height=basePosition.y+serveExit.y-Radius;
            serveLandTime=(serveFlightVelocity.y+Mathf.Sqrt(serveFlightVelocity.y*serveFlightVelocity.y+19.62f*Mathf.Max(0,height)))/9.81f;
        }
        if(gesture==Gesture.Set){
            setContact=new Vector3(0,.285f,.34f);
            setExit=setContact+new Vector3(0,.023f,.015f);
            ApplyPose(SetR,SetL,0);
            rig.FitSetFingerPads(basePosition+baseRotation*setContact,baseRotation,Radius,1f);
            rig.CaptureSetTriangle(basePosition+baseRotation*setContact);
            setReleasePoseR=SetReleaseR;setReleasePoseL=SetReleaseL;
            ApplyPose(setReleasePoseR,setReleasePoseL,0);rig.ApplySetTriangle(1f);
            MatchSetCenter(ref setReleasePoseR,ref setReleasePoseL,setExit,0);
            const float dt=.48f;
            setIncomingVelocity=(setContact-new Vector3(0,1.05f,2.2f)-new Vector3(0,-4.905f*dt*dt,0))/dt;
        }
        if(gesture==Gesture.Bump){
            ApplyPose(BumpR,BumpL,0,0,1f);
            PlatformGeometry(out Vector3 right,out Vector3 left,out Vector3 n);
            bumpSkinR=rig.MeasureSkinOffset(right,n);bumpSkinL=rig.MeasureSkinOffset(left,n);
            bumpContact=ToFrame(PlatformBallCenter());
            ApplyPose(BumpDownR,BumpDownL,0,0,1f);bumpExit=ToFrame(PlatformBallCenter());
            // Slowed demonstration of the last, fast segment of a real incoming serve.
            bumpIncomingStart=new Vector3(0,.92f,8.4f);
            const float flight=.53f;
            bumpIncomingVelocity=(bumpContact-bumpIncomingStart-new Vector3(0,-4.905f*flight*flight,0))/flight;
        }
        rig.SetReadyPose();ApplySample(0);
    }
    Vector3 ToFrame(Vector3 world)=>Quaternion.Inverse(baseRotation)*(world-basePosition);
    void ApplyPose(H right,H left,float tiltUp,float yaw=0,float platformGrip=0)
    {
        if(!manualTraining)eyes.localRotation=Quaternion.identity*Quaternion.Euler(-tiltUp,yaw,0);
        // Compensate for preview gaze tilt: shoulders stay in the original eye/body frame.
        rig.transform.SetPositionAndRotation(basePosition+baseRotation*anchorOffset,baseRotation*anchorRotation);
        rig.PoseDetailed(right,left,basePosition,baseRotation,platformGrip);
    }
    // Lower third of both forearms: equal contact above the wrists, not hands.
    void PlatformGeometry(out Vector3 right,out Vector3 left,out Vector3 normal)
    {
        var er=rig.BonePosition("forearm.R");var el=rig.BonePosition("forearm.L");
        var wr=rig.BonePosition("hand.R.control");var wl=rig.BonePosition("hand.L.control");
        right=Vector3.Lerp(er,wr,.67f);left=Vector3.Lerp(el,wl,.67f);
        Vector3 axis=((wr-er)+(wl-el)).normalized;
        normal=Vector3.Cross(axis,(right-left).normalized).normalized;
        if(Vector3.Dot(normal,baseRotation*Vector3.up)<0)normal=-normal;
    }
    public void GetPlatformSkin(out Vector3 right,out Vector3 left,out Vector3 normal)
    {
        PlatformGeometry(out right,out left,out normal);
        right+=normal*bumpSkinR;left+=normal*bumpSkinL;
    }
    Vector3 PlatformBallCenter()
    {
        GetPlatformSkin(out Vector3 r,out Vector3 l,out Vector3 n);
        var width=(r-l);float half=width.magnitude*.5f;
        n=Vector3.ProjectOnPlane(n,width.normalized).normalized;
        return (r+l)*.5f+n*Mathf.Sqrt(Mathf.Max(.0001f,Radius*Radius-half*half));
    }
    void MatchSetCenter(ref H r,ref H l,Vector3 at,float gaze)
    {
        for(int i=0;i<2;i++){
            r.wrist+=at-ToFrame(rig.SetTriangleCenter("R"));l.wrist+=at-ToFrame(rig.SetTriangleCenter("L"));
            ApplyPose(r,l,gaze);rig.ApplySetTriangle(1f);
        }
    }
    static float Ease(float a,float b,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
    static Vector3 Arc(Vector3 a,Vector3 b,float t,float height)=>Vector3.Lerp(a,b,t)+Vector3.up*(Mathf.Sin(Mathf.PI*t)*height);
    static float Duration(Gesture g)=>g==Gesture.Serve?3.5f:g==Gesture.Set?2.9f:g==Gesture.Attack?2.9f:2.9f;
    void ApplySample(float t)
    {
        H r=RightReady,l=LeftReady;Vector3 at=Vector3.zero;float gaze=0,yaw=0;bool placed=false;
        if(mode==Gesture.Serve)
        {
            if(t<.70f){
                Phase="HOLD_LEFT";l=ServeHoldLeft;r=RightReady;gaze=-15f;
            }else if(t<TossRelease){
                Phase="TOSS_LIFT";
                float lift=Mathf.InverseLerp(.70f,TossRelease,t);
                l=H.Lerp(ServeHoldLeft,ServeLiftLeft,Mathf.Pow(lift,4.8f));
                r=H.Lerp(RightReady,ServeCockRight,Ease(.72f,TossRelease,t));
                gaze=Mathf.Lerp(-15f,Mathf.Atan2(serveRelease.y,new Vector2(serveRelease.x,serveRelease.z).magnitude)*Mathf.Rad2Deg+6f,Mathf.Pow(lift,3.8f));
                yaw=Mathf.Atan2(serveRelease.x,serveRelease.z)*Mathf.Rad2Deg*.75f*Mathf.Pow(lift,3.8f);
            }else if(t<PalmStrike){
                Phase="TOSS_FLIGHT";
                float u=t-TossRelease;
                at=serveRelease+serveTossVelocity*u+new Vector3(0,-4.905f*u*u,0);placed=true;
                l=H.Lerp(ServeLiftLeft,LeftReady,Ease(TossRelease,1.58f,t));
                r=t<1.50f?H.Lerp(ServeCockRight,ServeDriveRight,Ease(1.37f,1.50f,t)):H.Lerp(ServeDriveRight,ServeStrikeRight,Mathf.Pow(Mathf.InverseLerp(1.50f,PalmStrike,t),2f));
                gaze=Mathf.Atan2(at.y,new Vector2(at.x,at.z).magnitude)*Mathf.Rad2Deg+6f;
                yaw=Mathf.Atan2(at.x,at.z)*Mathf.Rad2Deg*.75f;
            }else if(t<=PalmRelease){
                Phase="PALM_STRIKE";
                float u=Mathf.InverseLerp(PalmStrike,PalmRelease,t);
                r=H.Lerp(ServeStrikeRight,ServeContactEndRight,u);l=LeftReady;
                Vector3 look=Vector3.Lerp(serveContact,serveExit,u);
                gaze=Mathf.Atan2(look.y,new Vector2(look.x,look.z).magnitude)*Mathf.Rad2Deg+6f;
                yaw=Mathf.Atan2(look.x,look.z)*Mathf.Rad2Deg*.75f;
                // Keep the sphere tangent to the moving palm until the release keyframe.
                placed=true;
            }else{
                Phase=t<PalmRelease+.12f?"BALL_RELEASED":"FOLLOW_THROUGH";
                float u=t-PalmRelease;
                r=H.Lerp(ServeContactEndRight,ServeFollowRight,1f-Mathf.Pow(1f-Mathf.InverseLerp(PalmRelease,PalmRelease+.22f,t),2f));
                r=H.Lerp(r,RightReady,Ease(2.12f,2.67f,t));l=LeftReady;
                float contactLook=Mathf.Atan2(serveExit.y,new Vector2(serveExit.x,serveExit.z).magnitude)*Mathf.Rad2Deg+6f;
                gaze=Mathf.Lerp(contactLook,0f,Ease(PalmRelease,2.47f,t));
                yaw=Mathf.Lerp(Mathf.Atan2(serveExit.x,serveExit.z)*Mathf.Rad2Deg*.75f,0f,Ease(PalmRelease,2.47f,t));
                // Free flight starts at the exact final contact pose, never at the earlier strike point.
                float flight=Mathf.Min(u,serveLandTime);
                at=serveExit+serveFlightVelocity*flight+new Vector3(0,-4.905f*flight*flight,0);placed=true;
            }
            ApplyPose(r,l,gaze,yaw);
            if(t>=PalmStrike&&t<=PalmRelease)at=ToFrame(rig.GetPalmSkinPoint("R",serveRightSkin,out Vector3 contactNormal)+contactNormal*Radius);
            else if(!placed)at=ToFrame(rig.GetPalmSkinPoint("L",serveLeftSkin,out Vector3 normal)+normal*Radius);
        }
        else if(mode==Gesture.Set)
        {
            float rise=Ease(.10f,.72f,t);
            r=H.Lerp(RightReady,SetR,rise);l=H.Lerp(LeftReady,SetL,rise);
            float fit=Ease(.22f,.72f,t);

            if(t<SetHit){
                float u=Mathf.InverseLerp(0,SetHit,t)*.48f;
                at=new Vector3(0,1.05f,2.2f)+setIncomingVelocity*u+new Vector3(0,-4.905f*u*u,0);
                Phase=t<.85f?"HANDS_RISE":"TRIANGLE";

                gaze=Mathf.Atan2(at.y,new Vector2(at.x,at.z).magnitude)*Mathf.Rad2Deg+2f;
            }else if(t<=SetRelease){
                Phase="FINGERTIP_SET";fit=1;
                float u=Mathf.InverseLerp(SetHit,SetRelease,t);
                if(u<.36f){
                    float dip=u/.36f;r=H.Lerp(SetR,SetCushionR,dip);l=H.Lerp(SetL,SetCushionL,dip);
                    at=setContact+new Vector3(0,-.008f*dip,-.003f*dip);
                }else{
                    float push=(u-.36f)/.64f;r=H.Lerp(SetCushionR,SetReleaseR,push);l=H.Lerp(SetCushionL,SetReleaseL,push);
                    at=Vector3.Lerp(setContact+new Vector3(0,-.008f,-.003f),setExit,push);
                }
                gaze=Mathf.Atan2(at.y,new Vector2(at.x,at.z).magnitude)*Mathf.Rad2Deg+2f;
            }else{
                Phase=t<SetRelease+.15f?"SET_RELEASED":"FOLLOW_THROUGH";
                float extend=Ease(SetRelease,SetRelease+.16f,t);
                r=H.Lerp(setReleasePoseR,SetOutR,extend);l=H.Lerp(setReleasePoseL,SetOutL,extend);
                float recover=Ease(1.65f,2.20f,t);
                r=H.Lerp(r,RightReady,recover);l=H.Lerp(l,LeftReady,recover);
                fit=1-Ease(1.65f,2.20f,t);
                at=Flight(setExit,t-SetRelease,new Vector3(0,5.25f,3.8f));
                gaze=Mathf.Lerp(43f,0f,Ease(1.48f,2.40f,t));
            }
            ApplyPose(r,l,gaze);
            rig.ApplySetTriangle(fit);
            if(t>=SetHit&&t<=SetRelease){
                // Rotate both whole wrists around their cached sphere center; fingers stay fixed.
                MatchSetCenter(ref r,ref l,at,gaze);
            }
        }
        else
        {
            float grip=Ease(.08f,.68f,t);
            r=H.Lerp(RightReady,BumpR,grip);l=H.Lerp(LeftReady,BumpL,grip);
            if(t<BumpHit){
                Phase=t<.68f?"JOIN_FOREARMS":"PLATFORM_READY";
                float u=Mathf.InverseLerp(0,BumpHit,t)*.53f;
                at=bumpIncomingStart+bumpIncomingVelocity*u+new Vector3(0,-4.905f*u*u,0);
                float ballAngle=Mathf.Atan2(at.y,new Vector2(at.x,at.z).magnitude)*Mathf.Rad2Deg;
                gaze=Mathf.Lerp(ballAngle,-35f,.48f*Ease(.08f,.75f,t));
            }else if(t<=BumpRelease){
                Phase="FOREARM_CONTACT";float u=Mathf.InverseLerp(BumpHit,BumpRelease,t);
                r=H.Lerp(BumpR,BumpDownR,u);l=H.Lerp(BumpL,BumpDownL,u);gaze=-35f;
            }else{
                Phase=t<BumpRelease+.18f?"ABSORB_AND_GUIDE":"FOLLOW_THROUGH";
                r=H.Lerp(BumpDownR,BumpOutR,Ease(BumpRelease,BumpRelease+.18f,t));
                l=H.Lerp(BumpDownL,BumpOutL,Ease(BumpRelease,BumpRelease+.18f,t));
                float recover=Ease(1.70f,2.25f,t);
                r=H.Lerp(r,RightReady,recover);l=H.Lerp(l,LeftReady,recover);grip=1-recover;
                // Gentle upward pass toward the setter, not a powerful arm swing.
                at=Flight(bumpExit,t-BumpRelease,new Vector3(0,5.65f,4.4f));
                gaze=Mathf.Lerp(-35f,0f,Ease(BumpRelease,1.94f,t));
            }
            ApplyPose(r,l,gaze,0,grip);
            if(t>=BumpHit&&t<=BumpRelease)at=ToFrame(PlatformBallCenter());
        }
        ball.position=basePosition+baseRotation*at;
        float spin=mode==Gesture.Serve?5f*Mathf.InverseLerp(PalmStrike,PalmRelease,t)+Mathf.Max(0,t-PalmRelease)*8f:mode==Gesture.Set?Mathf.Max(0,t-SetRelease)*12f:t*40f;
        ball.rotation=baseRotation*Quaternion.Euler(spin,25f+spin*.6f,10f);
    }
    Vector3 Flight(Vector3 contact,float t,Vector3 velocity)
    {
        // Visual trajectory only; BALL001 will own actual collision and aerodynamics.
        Vector3 point=contact+velocity*t+new Vector3(0,-4.905f*t*t,0);
        float floor=Radius-basePosition.y;point.y=Mathf.Max(floor,point.y);return point;
    }
}


