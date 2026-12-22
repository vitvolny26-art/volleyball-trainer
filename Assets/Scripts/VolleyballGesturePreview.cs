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
    Vector3 serveRelease,serveContact,setContact,bumpContact;
    Gesture mode;
    float elapsed;
    bool active,paused;
    public Gesture Current => mode;
    public float Elapsed => elapsed;
    public bool Active => active;
    public string Phase {get;private set;}="READY";

    static H RightReady=>new H(new Vector3(.23f,-.21f,.43f),new Vector3(-.11f,.28f,.95f),new Vector3(-.20f,-.96f,.12f),new Vector3(.43f,-1,.04f));
    static H LeftReady=>new H(new Vector3(-.23f,-.21f,.43f),new Vector3(.11f,.28f,.95f),new Vector3(.20f,-.96f,.12f),new Vector3(-.43f,-1,.04f));
    static H ServeHoldLeft=>new H(new Vector3(-.19f,-.29f,.38f),new Vector3(.08f,.04f,1),Vector3.up,new Vector3(-.5f,-1,0),.12f,.18f,.1f);
    static H ServeLiftLeft=>new H(new Vector3(-.12f,.015f,.37f),new Vector3(.1f,.25f,.96f),new Vector3(.05f,.97f,-.18f),new Vector3(-.6f,-.6f,.2f),.03f,.05f,.02f);
    static H ServeCockRight=>new H(new Vector3(.30f,.075f,.10f),new Vector3(.03f,.88f,.47f),new Vector3(-.15f,-.3f,.94f),new Vector3(1,-.35f,-.5f),.04f,.04f,.05f);
    static H ServeStrikeRight=>new H(new Vector3(.13f,.145f,.24f),new Vector3(-.05f,.86f,.51f),new Vector3(.03f,-.30f,.95f),new Vector3(.46f,-.4f,0),.02f,.03f,.03f);
    static H ServeFollowRight=>new H(new Vector3(.12f,-.15f,.46f),new Vector3(-.1f,-.48f,.87f),new Vector3(0,-.93f,-.36f),new Vector3(.2f,-1,0),.08f,.1f,.08f);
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
        basePosition=eyes.position;baseRotation=eyes.rotation;baseLocalRotation=eyes.localRotation;anchorOffset=rig.transform.localPosition;anchorRotation=rig.transform.localRotation;
        ball.gameObject.SetActive(true);
        ApplyPose(ServeCockRight,ServeLiftLeft,0);
        serveRelease=ToFrame(rig.GetPalmCenter("L")+rig.GetPalmNormal("L")*Radius);
        ApplyPose(ServeStrikeRight,LeftReady,0);
        serveContact=ToFrame(rig.GetPalmCenter("R")+rig.GetPalmNormal("R")*Radius);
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
    void ApplyPose(H right,H left,float tiltUp)
    {
        eyes.localRotation=baseLocalRotation*Quaternion.Euler(-tiltUp,0,0);
        // Compensate for preview gaze tilt: shoulders stay in the original eye/body frame.
        rig.transform.SetPositionAndRotation(basePosition+baseRotation*anchorOffset,baseRotation*anchorRotation);
        rig.PoseDetailed(right,left,basePosition,baseRotation);
    }
    static float Ease(float a,float b,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
    static Vector3 Arc(Vector3 a,Vector3 b,float t,float height)=>Vector3.Lerp(a,b,t)+Vector3.up*(Mathf.Sin(Mathf.PI*t)*height);
    static float Duration(Gesture g)=>g==Gesture.Serve?3.5f:g==Gesture.Set?2.9f:2.9f;
    void ApplySample(float t)
    {
        H r=RightReady,l=LeftReady;Vector3 at=Vector3.zero;float gaze=0;bool placed=false;
        if(mode==Gesture.Serve)
        {
            if(t<.75f){Phase="HOLD_LEFT";r=H.Lerp(RightReady,ServeCockRight,.32f*Ease(.35f,.75f,t));l=ServeHoldLeft;gaze=-17f;}
            else if(t<1.20f){Phase="TOSS_LIFT";r=H.Lerp(H.Lerp(RightReady,ServeCockRight,.32f),ServeCockRight,Ease(.75f,1.2f,t));l=H.Lerp(ServeHoldLeft,ServeLiftLeft,Ease(.75f,1.2f,t));gaze=Mathf.Lerp(-17f,11f,Ease(.75f,1.2f,t));}
            else if(t<1.78f){Phase="TOSS_FLIGHT";float u=Ease(1.20f,1.78f,t);r=H.Lerp(ServeCockRight,ServeStrikeRight,Ease(1.42f,1.78f,t));l=H.Lerp(ServeLiftLeft,LeftReady,Ease(1.24f,1.65f,t));gaze=Mathf.Lerp(11,26,u);at=Arc(serveRelease,serveContact,Mathf.InverseLerp(1.2f,1.78f,t),.12f);placed=true;}
            else {Phase=t<2.10f?"STRIKE_RIGHT":"FOLLOW_THROUGH";float u=t-1.78f;r=H.Lerp(ServeStrikeRight,ServeFollowRight,Ease(1.78f,2.14f,t));r=H.Lerp(r,RightReady,Ease(2.18f,2.62f,t));l=LeftReady;gaze=Mathf.Lerp(26,0,Ease(1.8f,2.65f,t));at=Flight(serveContact,u,new Vector3(0,4.6f,12.9f));placed=true;}
            ApplyPose(r,l,gaze);
            if(!placed)at=ToFrame(rig.GetPalmCenter("L")+rig.GetPalmNormal("L")*Radius);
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
        float spin=mode==Gesture.Serve?Mathf.Max(0,t-1.20f)*22f:t*40f;
        ball.rotation=baseRotation*Quaternion.Euler(spin,25f+spin*.6f,10f);
    }
    Vector3 Flight(Vector3 contact,float t,Vector3 velocity)
    {
        // Visual trajectory only; BALL001 will own actual collision and aerodynamics.
        Vector3 point=contact+velocity*t+new Vector3(0,-4.905f*t*t,0);
        float floor=Radius-basePosition.y;point.y=Mathf.Max(floor,point.y);return point;
    }
}


