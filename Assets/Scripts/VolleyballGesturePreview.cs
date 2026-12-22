using UnityEngine;
using UnityEngine.InputSystem;
using H=VolleyballHandRig.HandPose;

[DisallowMultipleComponent]
public sealed class VolleyballGesturePreview : MonoBehaviour
{
    public enum Gesture { Serve=1, Set=2, Bump=3 }
    [SerializeField] VolleyballHandRig rig;
    [SerializeField] Transform ball;
    [SerializeField] Transform eyes;
    const float Radius=.107f;
    Vector3 basePosition,bodyPosition,anchorOffset;
    Quaternion baseRotation,bodyRotation,baseLocalRotation,anchorRotation;
    Vector3 serveRelease,serveContact,serveExit,setContact,bumpContact,serveTossVelocity,serveFlightVelocity;
    float serveLeftSkin,serveRightSkin,serveLandTime;
    const float TossRelease=1.30f, PalmStrike=1.73f, PalmRelease=1.80f;
    public float ServeLeftSkinOffset=>serveLeftSkin; public float ServeRightSkinOffset=>serveRightSkin;
    public Vector3 ServeBallCenter=>ball.position;
    Gesture mode;
    float elapsed;
    bool active,paused;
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
    static H SetR=>new H(new Vector3(.145f,.080f,.255f),new Vector3(-.37f,.79f,.49f),new Vector3(-.65f,.50f,.56f),new Vector3(1,-.35f,0),.12f,.23f,.08f);
    static H SetL=>new H(new Vector3(-.145f,.080f,.255f),new Vector3(.37f,.79f,.49f),new Vector3(.65f,.50f,.56f),new Vector3(-1,-.35f,0),.12f,.23f,.08f);
    static H SetOutR=>new H(new Vector3(.13f,.125f,.285f),new Vector3(-.29f,.74f,.60f),new Vector3(-.6f,.47f,.64f),new Vector3(.8f,-.35f,.2f));
    static H SetOutL=>new H(new Vector3(-.13f,.125f,.285f),new Vector3(.29f,.74f,.60f),new Vector3(.6f,.47f,.64f),new Vector3(-.8f,-.35f,.2f));
    static H BumpR=>new H(new Vector3(.033f,-.33f,.442f),new Vector3(-.06f,.04f,1),new Vector3(-1,.03f,0),new Vector3(.10f,-1,.25f),.83f,.92f,.1f);
    static H BumpL=>new H(new Vector3(-.033f,-.33f,.442f),new Vector3(.06f,.04f,1),new Vector3(1,.03f,0),new Vector3(-.10f,-1,.25f),.66f,.80f,.1f);
    static H BumpOutR=>new H(new Vector3(.034f,-.24f,.448f),new Vector3(-.06f,.14f,.98f),new Vector3(-1,0,-.06f),new Vector3(.1f,-1,.2f),.83f,.92f,.1f);
    static H BumpOutL=>new H(new Vector3(-.034f,-.24f,.448f),new Vector3(.06f,.14f,.98f),new Vector3(1,0,-.06f),new Vector3(-.1f,-1,.2f),.66f,.80f,.1f);

    public void Configure(VolleyballHandRig handRig,Transform eye,Transform previewBall){rig=handRig;eyes=eye;ball=previewBall;}
    void Awake(){if(ball)ball.gameObject.SetActive(false);}
    void Update()
    {
        var k=Keyboard.current;if(k==null)return;
        if(k.digit1Key.wasPressedThisFrame||k.numpad1Key.wasPressedThisFrame)Play(Gesture.Serve);
        if(k.digit2Key.wasPressedThisFrame||k.numpad2Key.wasPressedThisFrame)Play(Gesture.Set);
        if(k.digit3Key.wasPressedThisFrame||k.numpad3Key.wasPressedThisFrame)Play(Gesture.Bump);
        if(k.escapeKey.wasPressedThisFrame&&active)StopPreview();
        if(k.spaceKey.wasPressedThisFrame&&active)paused=!paused;
    }
    void LateUpdate()
    {
        if(!active)return;
        // The user can leave a preview at any time using their normal movement.
        if(Vector3.Distance(transform.position,bodyPosition)>.16f||Quaternion.Angle(transform.rotation,bodyRotation)>5f){StopPreview();return;}
        if(!paused)elapsed+=Time.deltaTime;
        ApplySample(elapsed);
        if(elapsed>Duration(mode)+.02f)StopPreview();
    }
    public void Play(Gesture gesture){Begin(gesture);paused=false;elapsed=0;}
    // Deterministic timeline sample for lesson previews and later scrubbing.
    public void Sample(Gesture gesture,float seconds){Begin(gesture);paused=true;elapsed=Mathf.Clamp(seconds,0,Duration(gesture));ApplySample(elapsed);}
    public void StopPreview()
    {
        if(!active)return;active=false;paused=false;eyes.localRotation=baseLocalRotation;
        rig.transform.localPosition=anchorOffset;rig.transform.localRotation=anchorRotation;rig.SetReadyPose();ball.gameObject.SetActive(false);Phase="READY";
    }
    void OnDisable(){if(active&&rig&&eyes&&ball)StopPreview();}
    void Begin(Gesture gesture)
    {
        if(active)StopPreview();mode=gesture;active=true;paused=true;bodyPosition=transform.position;bodyRotation=transform.rotation;
        basePosition=eyes.position;baseRotation=gesture==Gesture.Serve?transform.rotation:eyes.rotation;baseLocalRotation=eyes.localRotation;anchorOffset=rig.transform.localPosition;anchorRotation=rig.transform.localRotation;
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
        ApplyPose(SetR,SetL,0);
        // Ball rests above both fingertip pads, between the mirrored hands.
        Vector3 sA=rig.BonePosition("f_middle.02.R"),sB=rig.BonePosition("f_middle.02.L");
        setContact=ToFrame((sA+sB)*.5f+baseRotation*new Vector3(0,.085f,.035f));
        ApplyPose(BumpR,BumpL,0);
        Vector3 foreR=Vector3.Lerp(rig.BonePosition("forearm.R"),rig.BonePosition("hand.R.control"),.58f),foreL=Vector3.Lerp(rig.BonePosition("forearm.L"),rig.BonePosition("hand.L.control"),.58f);
        bumpContact=ToFrame((foreR+foreL)*.5f+baseRotation*new Vector3(0,.137f,.018f));
        rig.SetReadyPose();ApplySample(0);
    }
    Vector3 ToFrame(Vector3 world)=>Quaternion.Inverse(baseRotation)*(world-basePosition);
    void ApplyPose(H right,H left,float tiltUp,float yaw=0)
    {
        eyes.localRotation=(mode==Gesture.Serve?Quaternion.identity:baseLocalRotation)*Quaternion.Euler(-tiltUp,yaw,0);
        // Compensate for preview gaze tilt: shoulders stay in the original eye/body frame.
        rig.transform.SetPositionAndRotation(basePosition+baseRotation*anchorOffset,baseRotation*anchorRotation);
        rig.PoseDetailed(right,left,basePosition,baseRotation);
    }
    static float Ease(float a,float b,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
    static Vector3 Arc(Vector3 a,Vector3 b,float t,float height)=>Vector3.Lerp(a,b,t)+Vector3.up*(Mathf.Sin(Mathf.PI*t)*height);
    static float Duration(Gesture g)=>g==Gesture.Serve?3.5f:g==Gesture.Set?2.9f:2.9f;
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
            const float contact=1.25f;
            r=H.Lerp(RightReady,SetR,Ease(.15f,.87f,t));l=H.Lerp(LeftReady,SetL,Ease(.15f,.87f,t));gaze=23*Ease(.15f,.9f,t);
            if(t<contact){Phase=t<.88f?"HANDS_RISE":"TRIANGLE";at=Arc(new Vector3(0,.34f,1.8f),setContact,Mathf.InverseLerp(0,contact,t),.12f);}
            else{Phase=t<1.57f?"FINGERTIP_SET":"FOLLOW_THROUGH";r=H.Lerp(SetR,SetOutR,Ease(contact,1.52f,t));l=H.Lerp(SetL,SetOutL,Ease(contact,1.52f,t));r=H.Lerp(r,RightReady,Ease(1.65f,2.2f,t));l=H.Lerp(l,LeftReady,Ease(1.65f,2.2f,t));gaze=Mathf.Lerp(23,0,Ease(1.65f,2.35f,t));at=Flight(setContact,t-contact,new Vector3(0,3.6f,3.7f));}
            ApplyPose(r,l,gaze);
        }
        else
        {
            const float contact=1.2f;
            r=H.Lerp(RightReady,BumpR,Ease(.15f,.84f,t));l=H.Lerp(LeftReady,BumpL,Ease(.15f,.84f,t));
            gaze=-28*Ease(.10f,.72f,t);
            if(t<contact){Phase=t<.84f?"JOIN_FOREARMS":"PLATFORM_READY";at=Arc(new Vector3(0,.04f,2.4f),bumpContact,Mathf.InverseLerp(0,contact,t),.12f);}
            else{Phase=t<1.48f?"FOREARM_CONTACT":"FOLLOW_THROUGH";r=H.Lerp(BumpR,BumpOutR,Ease(contact,1.47f,t));l=H.Lerp(BumpL,BumpOutL,Ease(contact,1.47f,t));r=H.Lerp(r,RightReady,Ease(1.65f,2.25f,t));l=H.Lerp(l,LeftReady,Ease(1.65f,2.25f,t));gaze=Mathf.Lerp(-28,0,Ease(contact,1.9f,t));at=Flight(bumpContact,t-contact,new Vector3(0,4.3f,4.3f));}
            ApplyPose(r,l,gaze);
        }
        ball.position=basePosition+baseRotation*at;
        float spin=mode==Gesture.Serve?5f*Mathf.InverseLerp(PalmStrike,PalmRelease,t)+Mathf.Max(0,t-PalmRelease)*8f:t*40f;
        ball.rotation=baseRotation*Quaternion.Euler(spin,25f+spin*.6f,10f);
    }
    Vector3 Flight(Vector3 contact,float t,Vector3 velocity)
    {
        // Visual trajectory only; BALL001 will own actual collision and aerodynamics.
        Vector3 point=contact+velocity*t+new Vector3(0,-4.905f*t*t,0);
        float floor=Radius-basePosition.y;point.y=Mathf.Max(floor,point.y);return point;
    }
}


