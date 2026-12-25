using System;
using UnityEngine;
using UnityEngine.InputSystem;
using G=VolleyballGesturePreview.Gesture;
using VolleyballTrainer.Attack;
using VolleyballTrainer.Technique;

public sealed class LessonScore
{
    public const int Limit=15;
    public int Good{get;private set;} public int Bad{get;private set;}
    public bool Finished=>Good>=Limit||Bad>=Limit;
    public bool Won=>Good>=Limit;
    public void Reset(){Good=Bad=0;}
    public bool Record(bool success){if(Finished)return false;if(success)Good++;else Bad++;return true;}
}
public struct LessonFlight
{
    public Vector3 start,velocity;
    public Vector3 At(float t)=>start+velocity*t+Vector3.down*(4.905f*t*t);
    public float DescendingAt(float height){
        float discriminant=velocity.y*velocity.y+19.62f*(start.y-height);
        return discriminant<0?-1f:(velocity.y+Mathf.Sqrt(discriminant))/9.81f;
    }
    public static LessonFlight To(Vector3 start,Vector3 end,float t)=>new LessonFlight{start=start,velocity=(end-start+Vector3.up*(4.905f*t*t))/t};

    public Vector3 VelocityAt(float t)=>velocity+Vector3.down*(9.81f*t);
}

// Continuous ball-sphere contact with the actual regulation mesh and rounded tape edges.
// Coordinates match CourtBuilder: mesh 8.5m wide, 1.43–2.43m high, tape 35mm thick.
public sealed class LessonNetPath
{
    public const float Radius=.107f, HalfWidth=4.25f, Bottom=1.43f, Top=2.43f, HalfThickness=.0175f;
    public struct Hit {public float time;public Vector3 center,normal,before,after;public bool tape;}
    struct Segment {public LessonFlight flight;public float start,duration;}
    readonly System.Collections.Generic.List<Segment> segments=new System.Collections.Generic.List<Segment>();
    readonly System.Collections.Generic.List<Hit> contacts=new System.Collections.Generic.List<Hit>();
    public System.Collections.Generic.IReadOnlyList<Hit> Contacts=>contacts;
    public bool HitNet=>contacts.Count>0;
    public bool HitMesh=>contacts.Exists(h=>!h.tape);
    public float Duration{get;private set;}
    public Vector3 End=>At(Duration);

    struct Sample {public float time;public Vector3 position;public Quaternion rotation;}
    readonly System.Collections.Generic.List<Sample> samples=new System.Collections.Generic.List<Sample>();
    public bool Integrated=>samples.Count>0;
    public bool HasLanding{get;private set;}
    public Vector3 LandingPoint{get;private set;}
    public float LandingTime{get;private set;}
    public int FloorBounces{get;private set;}
    public float InitialSpeed{get;private set;}
    public float FinalSpeed{get;private set;}
    int SampleIndex(float t){int lo=0,hi=samples.Count-1;while(lo<hi){int mid=(lo+hi+1)/2;if(samples[mid].time<=t)lo=mid;else hi=mid-1;}return lo;}
    public Quaternion RotationAt(float t){
        if(!Integrated)return Quaternion.Euler(t*45f,t*20f,0);
        int i=SampleIndex(t);if(i==samples.Count-1)return samples[i].rotation;
        return Quaternion.Slerp(samples[i].rotation,samples[i+1].rotation,Mathf.InverseLerp(samples[i].time,samples[i+1].time,t));
    }
    public float DescendingAtHeight(float height){
        for(int i=1;i<samples.Count;i++){
            if(HasLanding&&samples[i].time>LandingTime+.005f)break;
            var a=samples[i-1];var b=samples[i];
            if(a.position.y>=height&&b.position.y<height)return Mathf.Lerp(a.time,b.time,Mathf.InverseLerp(a.position.y,b.position.y,height));
        }
        return HasLanding?LandingTime:Duration;
    }
    public static LessonNetPath SolveIntegrated(VolleyballBallState initial,uint seed){
        const float h=1f/240f;
        var p=new LessonNetPath();var s=initial;s.Time=0;Quaternion rot=Quaternion.identity;
        p.InitialSpeed=s.Velocity.magnitude;p.samples.Add(new Sample{time=0,position=s.Position,rotation=rot});
        for(int i=0;i<1440;i++){
            var next=VolleyballBallIntegrator.Step(s,h,seed);float floorTime=float.PositiveInfinity;
            if(s.Position.y>=Radius-.0001f&&next.Position.y<=Radius&&next.Velocity.y<0)floorTime=h*Mathf.InverseLerp(s.Position.y,next.Position.y,Radius);
            var local=new LessonFlight{start=s.Position,velocity=s.Velocity};
            bool hitNet=FindHit(local,h,out Hit hit)&&hit.time<=floorTime&&p.contacts.Count<12;
            float step=hitNet?Mathf.Max(.00001f,hit.time):float.IsInfinity(floorTime)?h:Mathf.Max(.00001f,floorTime);
            var advanced=VolleyballBallIntegrator.Step(s,step,seed);
            if(s.AngularVelocity.sqrMagnitude>1e-8f)rot=Quaternion.AngleAxis(s.AngularVelocity.magnitude*step*Mathf.Rad2Deg,s.AngularVelocity.normalized)*rot;
            s=advanced;
            if(hitNet){
                s.Position=hit.center+hit.normal*.0015f;
                var c=new VolleyballContact{Point=hit.center-hit.normal*Radius,Normal=hit.normal,SurfaceVelocity=Vector3.zero,Kind=VolleyballContactKind.Net,Restitution=hit.tape?.42f:.23f,Friction=hit.tape?.155f:.423f};
                hit.time=s.Time;hit.before=s.Velocity;s=VolleyballBallContactSolver.Resolve(s,c);hit.after=s.Velocity;p.contacts.Add(hit);
            }else if(!float.IsInfinity(floorTime)){
                s.Position.y=Radius;if(!p.HasLanding){p.HasLanding=true;p.LandingTime=s.Time;p.LandingPoint=s.Position;}
                var c=VolleyballBallContactSolver.Floor(s.Position-Vector3.up*Radius,Vector3.up);c.Restitution=.27f;c.Friction=.46f;
                s=VolleyballBallContactSolver.Resolve(s,c);p.FloorBounces++;
                if(s.Velocity.y<.55f||p.FloorBounces>=3){s.Velocity=Vector3.zero;s.AngularVelocity=Vector3.zero;p.samples.Add(new Sample{time=s.Time,position=s.Position,rotation=rot});break;}
                s.Position.y=Radius+.0005f;
            }
            s.AngularVelocity=Vector3.ClampMagnitude(s.AngularVelocity,90f);p.samples.Add(new Sample{time=s.Time,position=s.Position,rotation=rot});
        }
        p.Duration=p.samples[p.samples.Count-1].time;p.FinalSpeed=s.Velocity.magnitude;return p;
    }

    public bool CrossedAboveNet(float direction){
        if(Integrated){
            for(int i=1;i<samples.Count;i++){
                var a=samples[i-1];var b=samples[i];if(HasLanding&&b.time>LandingTime+.005f)break;
                if(a.position.z*direction<=0&&b.position.z*direction>0){
                    Vector3 at=Vector3.Lerp(a.position,b.position,Mathf.InverseLerp(a.position.z,b.position.z,0));
                    if(at.y>=Top+Radius-.002f&&Mathf.Abs(at.x)<=4f-Radius)return true;
                }
            }return false;
        }
        foreach(var segment in segments){
            var f=segment.flight;
            if(f.velocity.z*direction<=0)continue;
            float t=-f.start.z/f.velocity.z;
            if(t<0||t>segment.duration)continue;
            Vector3 p=f.At(t);
            if(p.y>=Top+Radius-.002f&&Mathf.Abs(p.x)<=4f-Radius)return true;
        }
        return false;
    }
    public Vector3 At(float t){
        if(Integrated){
            int i=SampleIndex(t);if(i==samples.Count-1)return samples[i].position;
            return Vector3.Lerp(samples[i].position,samples[i+1].position,Mathf.InverseLerp(samples[i].time,samples[i+1].time,t));
        }
        if(segments.Count==0)return Vector3.zero;
        t=Mathf.Clamp(t,0,Duration);
        for(int i=segments.Count-1;i>=0;i--)if(t>=segments[i].start)return segments[i].flight.At(Mathf.Min(segments[i].duration,t-segments[i].start));
        return segments[0].flight.start;
    }
    static Vector3 Closest(Vector3 p)=>new Vector3(Mathf.Clamp(p.x,-HalfWidth,HalfWidth),Mathf.Clamp(p.y,Bottom,Top),Mathf.Clamp(p.z,-HalfThickness,HalfThickness));
    static float DistanceSquared(LessonFlight f,float t){Vector3 p=f.At(t);return (p-Closest(p)).sqrMagnitude;}
    static bool FindHit(LessonFlight f,float duration,out Hit hit){
        hit=default;
        // Only search the short interval in which the sphere can reach the net in Z.
        float a=0,b=duration,depth=HalfThickness+Radius;
        if(Mathf.Abs(f.velocity.z)<.00001f){if(Mathf.Abs(f.start.z)>depth)return false;}
        else{
            float t1=(-depth-f.start.z)/f.velocity.z,t2=(depth-f.start.z)/f.velocity.z;
            a=Mathf.Max(0,Mathf.Min(t1,t2));b=Mathf.Min(duration,Mathf.Max(t1,t2));if(b<a)return false;
        }
        float rr=Radius*Radius;float previous=a;
        int n=Mathf.Max(1,Mathf.CeilToInt((b-a)/.002f));
        for(int i=0;i<=n;i++){
            float t=Mathf.Lerp(a,b,i/(float)n);
            if(DistanceSquared(f,t)<=rr+1e-8f){
                float lo=previous,hi=t;
                for(int j=0;j<14;j++){float mid=(lo+hi)*.5f;if(DistanceSquared(f,mid)<=rr)hi=mid;else lo=mid;}
                Vector3 p=f.At(hi),q=Closest(p),normal=p-q;
                if(normal.sqrMagnitude<1e-10f)normal=Vector3.back*Mathf.Sign(f.velocity.z);else normal.Normalize();
                Vector3 v=f.VelocityAt(hi);float vn=Vector3.Dot(v,normal);
                if(vn<-.005f){
                    bool tape=q.y>=Top-.07f||q.y<=Bottom+.05f;
                    Vector3 tangent=v-vn*normal;
                    Vector3 after=tangent*(tape?.78f:.48f)-vn*normal*(tape?.42f:.23f);
                    hit=new Hit{time=hi,center=p,normal=normal,before=v,after=after,tape=tape};return true;
                }
            }
            previous=t;
        }
        return false;
    }
    public static LessonNetPath Solve(LessonFlight initial,float normalEnd){
        var path=new LessonNetPath();LessonFlight f=initial;float elapsed=0,limit=Mathf.Max(.001f,normalEnd);
        for(int i=0;i<8;i++){
            if(!FindHit(f,limit,out Hit hit)){
                path.segments.Add(new Segment{flight=f,start=elapsed,duration=limit});path.Duration=elapsed+limit;return path;
            }
            path.segments.Add(new Segment{flight=f,start=elapsed,duration=hit.time});
            elapsed+=hit.time;hit.time=elapsed;path.contacts.Add(hit);
            // After a net contact, keep the moving ball visible until it actually reaches sand.
            f=new LessonFlight{start=hit.center+hit.normal*.0015f,velocity=hit.after};
            limit=Mathf.Max(.001f,f.DescendingAt(Radius));
        }
        // A pathological repeated edge contact is damped to a drop outside the net.
        var last=path.contacts[path.contacts.Count-1];
        float side=Mathf.Abs(last.center.z)>.001f?Mathf.Sign(last.center.z):Mathf.Sign(-last.before.z);
        f=new LessonFlight{start=new Vector3(last.center.x,last.center.y,side*(HalfThickness+Radius+.002f)),velocity=new Vector3(f.velocity.x*.25f,Mathf.Min(0,f.velocity.y),side*.15f)};
        limit=Mathf.Max(.001f,f.DescendingAt(Radius));path.segments.Add(new Segment{flight=f,start=elapsed,duration=limit});path.Duration=elapsed+limit;return path;
    }
}
[DefaultExecutionOrder(30)]
public sealed class VolleyballTraining : MonoBehaviour
{
    public enum Round { Menu, Ready, Approach, Flight, Feedback, Completed }
    [SerializeField] VolleyballGesturePreview preview;
    [SerializeField] CourtPlayer player;
    [SerializeField] Transform eyes;
    [SerializeField] TrainingOpponent opponent;
    public readonly LessonScore Score=new LessonScore();
    public Round State{get;private set;}=Round.Menu;
    public G Lesson{get;private set;}=G.Serve;
    public int Difficulty{get;private set;}=1;
    public float TimingError{get;private set;}
    public float Power{get;private set;}
    public string Message{get;private set;}="";
    public Vector3 Target{get;private set;} public Vector3 IncomingStation{get;private set;}
    public bool HasButtonDown=>pressed;
    public bool HandsReady=>handsReady;
    public float TrialTime=>clock;
    public float HitCue=>cue;
    public float ActualRelease=>releaseAt;
    public bool TrainingActive=>State!=Round.Menu;
    float clock,feedback,pressTime,heldTime,handsRaisedAt,releaseAt,contactAt,cue,receiverStart,receiverEnd,windup,window;
    bool pressed,charging,handsReady,validContact,plannedSuccess,waitingForNextAction;
    TechniqueEvaluation lastTechniqueEvaluation;
    bool hasTechniqueEvaluation;
    readonly VolleyballTrainer.Technique.TechniqueSessionStats techniqueStats = new VolleyballTrainer.Technique.TechniqueSessionStats();
    readonly VolleyballTrainer.Technique.TechniqueSessionStats setTechniqueStats = new VolleyballTrainer.Technique.TechniqueSessionStats();
    readonly VolleyballTrainer.Technique.TechniqueSessionStats attackTechniqueStats = new VolleyballTrainer.Technique.TechniqueSessionStats();
    Attack001Lesson attackLesson;
    string techniqueSummary;
    public string FinalReport=>State==Round.Completed?techniqueSummary:null;
    public int TechniqueObservationCount=>techniqueStats.Count+setTechniqueStats.Count+attackTechniqueStats.Count;
    int attempts;
    Vector3 earlyAim,actualContact,impactBall,flightEnd,tossStart,opponentStrike;
    LessonFlight incoming,flight;
    VolleyballBallState incomingLaunch;
    LessonNetPath incomingPath;
    float incomingTime;
    LessonNetPath netPath;
    public LessonNetPath ActiveFlight=>netPath;
    float flightDuration,flightClock,nextAimUpdate;
    LineRenderer targetRing,incomingRing,aimRing;
    Material targetMat,incomingMat,aimMat;
    GUIStyle title,label,large,small,helpText,helpButton;
    public bool HelpVisible{get;private set;}=true;
    public void ToggleHelp(){HelpVisible=!HelpVisible;}
    readonly System.Random rng=new System.Random(23450);
    const float Radius=.107f;
    public void Configure(VolleyballGesturePreview p,CourtPlayer c,Transform e,TrainingOpponent o){preview=p;player=c;eyes=e;opponent=o;}
    void Start(){preview.TrainingOwnsInput=true;BuildMarkers();}
    float Sign=>player.FarSide?-1f:1f;
    float RandomRange(float a,float b)=>a+(b-a)*(float)rng.NextDouble();
    public static float TimingWindow(int level)=>level==1?.24f:level==2?.16f:.095f;
    public static float PositionTolerance(int level)=>level==1?.70f:level==2?.46f:.30f;
    public static float TargetRadius(int level)=>level==1?2.2f:level==2?1.55f:1.05f;
    public static float ChargePower(float seconds)=>Mathf.Clamp01(seconds/.40f);
    public static bool AccurateTiming(float down,float ideal,int level)=>Mathf.Abs(down-ideal)<=TimingWindow(level);
    public void StartLesson(G lesson,int level){
        preview.StopPreview();
        techniqueStats.Reset();setTechniqueStats.Reset();attackTechniqueStats.Reset();
        hasTechniqueEvaluation=false;lastTechniqueEvaluation=default;techniqueSummary=null;waitingForNextAction=false;
        if(lesson==G.Attack) attackLesson=new Attack001Lesson(AttackLessonConfig.Default);Lesson=lesson;Difficulty=Mathf.Clamp(level,1,3);Score.Reset();attempts=0;State=Round.Ready;
        player.LessonActive=true;player.LessonUiCursor=false;player.SetLessonStation(player.FarSide,lesson==G.Serve?9.0f:5.7f);
        if(Application.platform!=RuntimePlatform.WebGLPlayer){Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;}
        if(opponent)opponent.Show(lesson==G.Bump||lesson==G.Attack,player.FarSide);
        PrepareRound();
    }
    public void ExitLesson(){
        preview.StopPreview();preview.HideTrainingBall();State=Round.Menu;player.LessonActive=false;player.LessonUiCursor=false;
        if(opponent)opponent.Show(false,false);
        Cursor.lockState=CursorLockMode.None;Cursor.visible=true;SetMarkerVisible(false);Message="";
    }
    void PrepareRound(){
        float sign=Sign;float targetX=Difficulty==1?0:RandomRange(-2.2f,2.2f);
        if(Lesson==G.Serve)Target=new Vector3(targetX,.107f,sign*(Difficulty==1?4.6f:RandomRange(2.6f,6.6f)));
        else Target=new Vector3(targetX,Lesson==G.Attack?2.95f:2.45f,-sign*(Difficulty==1?1.9f:RandomRange(.8f,2.9f)));
        if(Lesson==G.Serve)IncomingStation=player.transform.position;
        else{
            Vector3 baseStation=player.transform.position;
            if(Difficulty==1)IncomingStation=new Vector3(baseStation.x,.02f,baseStation.z);
            else{
                // Exactly one step on level 2, several on level 3. Random direction,
                // bounded to the player's own side. The ball target stays fixed after launch.
                float distance=Difficulty==2?RandomRange(.85f,1.15f):RandomRange(1.9f,2.7f);
                Vector2 direction=new Vector2(Mathf.Sin(attempts*2.39f+.7f),Mathf.Cos(attempts*2.39f+.7f));
                Vector3 goal=baseStation+new Vector3(direction.x*distance,0,direction.y*distance);
                goal.x=Mathf.Clamp(goal.x,-3.6f,3.6f);goal.z=-sign*Mathf.Clamp(-sign*goal.z,2.5f,7.5f);
                if(Vector2.Distance(new Vector2(baseStation.x,baseStation.z),new Vector2(goal.x,goal.z))<distance*.66f){
                    goal=baseStation-new Vector3(direction.x*distance,0,direction.y*distance);
                    goal.x=Mathf.Clamp(goal.x,-3.6f,3.6f);goal.z=-sign*Mathf.Clamp(-sign*goal.z,2.5f,7.5f);
                }
                IncomingStation=new Vector3(goal.x,.02f,goal.z);
            }
        }
        State=Round.Ready;clock=0;feedback=0;waitingForNextAction=false;pressed=charging=false;handsReady=Lesson!=G.Bump;Power=0;
        Message=Lesson==G.Serve?"ЛКМ — подбросить мяч":Lesson==G.Attack?"Атака: экспериментальный режим без подключенного прыжка":"Встань в зелёную зону. ЛКМ / ПКМ в момент контакта";
        UpdateMarkers();
    }
    void Update(){
        var k=Keyboard.current;var m=Mouse.current;if(k==null)return;
        G chosen=G.Serve;bool choose=false;
        if(k.digit1Key.wasPressedThisFrame||k.numpad1Key.wasPressedThisFrame){chosen=G.Serve;choose=true;}
        if(k.digit2Key.wasPressedThisFrame||k.numpad2Key.wasPressedThisFrame){chosen=G.Set;choose=true;}
        if(k.digit3Key.wasPressedThisFrame||k.numpad3Key.wasPressedThisFrame){chosen=G.Bump;choose=true;}
        if(k.digit4Key.wasPressedThisFrame||k.numpad4Key.wasPressedThisFrame){chosen=G.Attack;choose=true;}
        if(choose){
            if(k.leftShiftKey.isPressed||k.rightShiftKey.isPressed){ExitLesson();preview.Play(chosen);}
            else StartLesson(chosen,Difficulty);
            return;
        }
        if(k.escapeKey.wasPressedThisFrame&&TrainingActive){ExitLesson();return;}
        if(!TrainingActive)return;
        if(k.hKey.wasPressedThisFrame)ToggleHelp();
        if(k.tabKey.wasPressedThisFrame){player.LessonUiCursor=!player.LessonUiCursor;if(player.LessonUiCursor||Application.platform==RuntimePlatform.WebGLPlayer){Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}else{Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;}}
        if(k.f1Key.wasPressedThisFrame&&State!=Round.Approach&&State!=Round.Flight){StartLesson(Lesson,1);return;}
        if(k.f2Key.wasPressedThisFrame&&State!=Round.Approach&&State!=Round.Flight){StartLesson(Lesson,2);return;}
        if(k.f3Key.wasPressedThisFrame&&State!=Round.Approach&&State!=Round.Flight){StartLesson(Lesson,3);return;}
        if(player.LessonUiCursor||(Application.platform==RuntimePlatform.WebGLPlayer&&Cursor.lockState!=CursorLockMode.Locked))return;
        bool left=!player.LessonUiCursor&&!player.ConsumedCursorClick&&m!=null&&m.leftButton.wasPressedThisFrame,right=!player.LessonUiCursor&&m!=null&&m.rightButton.wasPressedThisFrame;
        bool leftUp=m!=null&&m.leftButton.wasReleasedThisFrame,rightUp=m!=null&&m.rightButton.wasReleasedThisFrame;
        if(State==Round.Ready){
            if(Lesson==G.Serve){if(left)BeginAttempt();}
            else{feedback+=Time.deltaTime;if(feedback>.85f)BeginAttempt();}
            return;
        }
        if(State==Round.Approach){
            if(Lesson==G.Bump&&left)RaisePlatform();
            if(Lesson==G.Set||Lesson==G.Attack?left:right)RegisterPress();
            if(Lesson==G.Set||Lesson==G.Attack?leftUp:rightUp)RegisterRelease();
        }
        if(State==Round.Completed&&(k.enterKey.wasPressedThisFrame||k.numpadEnterKey.wasPressedThisFrame))StartLesson(Lesson,Difficulty);
    }
    // Both live input and deterministic QA use exactly these round transitions.
    public void RaisePlatform(){if(State==Round.Approach&&Lesson==G.Bump&&!handsReady){handsReady=true;handsRaisedAt=clock;Message="Платформа готова. ПКМ — принять";}}
    public void RegisterPress(){if(State!=Round.Approach||pressed)return;pressed=true;charging=true;pressTime=clock;TimingError=clock-cue;earlyAim=eyes.forward;}
    public void RegisterRelease(){if(!charging)return;charging=false;heldTime=Mathf.Max(0,clock-pressTime);Power=ChargePower(heldTime);}
    public void AdvanceRound(float dt){if(State==Round.Approach)StepApproach(dt);else if(State==Round.Flight)StepFlight(dt);else if(State==Round.Feedback)StepFeedback(dt);}
    void LateUpdate(){
        if(State==Round.Menu||State==Round.Completed||player.LessonUiCursor||(Application.platform==RuntimePlatform.WebGLPlayer&&Cursor.lockState!=CursorLockMode.Locked))return;
        if(State==Round.Approach||State==Round.Flight)AdvanceRound(Time.deltaTime);
        else if(State==Round.Feedback)StepFeedback(Time.deltaTime);
        UpdateMarkers();
    }
    void StepFeedback(float dt){
        feedback+=dt;
        if(waitingForNextAction)return;
        if(feedback>1.10f){
            preview.StopPreview();preview.HideTrainingBall();
            if(Score.Finished)CompleteLesson();
            else waitingForNextAction=true;
        }
    }
    void CompleteLesson(){
        if(State!=Round.Feedback||!Score.Finished)return;
        waitingForNextAction=false;State=Round.Completed;SetMarkerVisible(false);
        string lessonName=Lesson==G.Serve?"Подача":Lesson==G.Set?"Верхний пас":Lesson==G.Bump?"Приём":"Атака (прототип)";
        techniqueSummary=lessonName+"\nУспехи: "+Score.Good+" · Ошибки: "+Score.Bad+"\nТехника по камере не измерялась.";
        Message=Score.Won?"УРОК ПРОЙДЕН":"УРОК НЕ ПРОЙДЕН";
    }
    public void NextAction(){
        if(State==Round.Feedback&&waitingForNextAction){
            waitingForNextAction=false;
            PrepareRound();
            return;
        }
        if(State==Round.Completed)StartLesson(Lesson,Difficulty);
    }
    public void BeginAttempt(){
        if(State!=Round.Ready||Score.Finished)return;
        attempts++;clock=0;pressed=charging=false;heldTime=Power=0;handsReady=Lesson!=G.Bump;TimingError=0;Message="";
        preview.BeginTraining(Lesson);preview.AdvanceTraining(VolleyballGesturePreview.TrainingHit(Lesson));
        Vector3 relative=Quaternion.Inverse(player.transform.rotation)*(preview.TrainingContact-eyes.position);
        // Incoming target is fixed in world coordinates, not glued to the player.
        if(Lesson!=G.Serve){
            float sign=Sign;Vector3 facing=Vector3.forward*sign;
            actualContact=IncomingStation+new Vector3(0,eyes.position.y-player.transform.position.y+relative.y,0)+facing*relative.z+Vector3.right*(sign*relative.x);
            if(Lesson==G.Bump){
                windup=.85f;receiverStart=windup;receiverEnd=windup+(Difficulty==1?1.70f:Difficulty==2?1.32f:1.04f);
                if(opponent){opponent.Show(true,player.FarSide);opponent.Pose(.30f);tossStart=opponent.LeftPalm;opponent.Pose(.85f);opponentStrike=opponent.RightPalm;opponent.Pose(0);}
                else{tossStart=new Vector3(0,1.30f,sign*8.6f);opponentStrike=new Vector3(0,2.15f,sign*8.3f);}
                incoming=LessonFlight.To(opponentStrike,actualContact,1.16f);
            }else{
                windup=0;receiverStart=0;receiverEnd=Difficulty==1?1.90f:Difficulty==2?1.45f:1.12f;
                Vector3 feed=new Vector3(IncomingStation.x,3.55f,-sign*1.35f);
                incoming=LessonFlight.To(feed,actualContact,.82f);
            }
            // Real fixed-time aerodynamic feed. Keep the incoming target planted in world space.
            incomingTime=receiverEnd-receiverStart;
            Vector3 feedSpin=Vector3.right*(Lesson==G.Bump?4f:1.5f)*-Sign;
            uint feedSeed=(uint)attempts+1000u;
            for(int retry=0;retry<4;retry++){
                incomingLaunch=VolleyballBallIntegrator.To(incoming.start,actualContact,incomingTime,feedSpin,feedSeed);
                incomingPath=LessonNetPath.SolveIntegrated(incomingLaunch,feedSeed);
                if(!incomingPath.HitNet||incomingPath.Contacts[0].time>=incomingTime)break;
                if(retry<3)incomingTime+=.12f;
            }
            receiverEnd=receiverStart+incomingTime;
            contactAt=receiverEnd;releaseAt=contactAt+(VolleyballGesturePreview.TrainingRelease(Lesson)-VolleyballGesturePreview.TrainingHit(Lesson));
        }else{windup=0;contactAt=VolleyballGesturePreview.TrainingHit(Lesson);releaseAt=VolleyballGesturePreview.TrainingRelease(Lesson);}
        cue=contactAt-(Lesson==G.Set?.19f:.28f);window=TimingWindow(Difficulty);State=Round.Approach;
        preview.AdvanceTraining(0);
    }
    void StepApproach(float dt){
        clock+=dt;
        if(charging){heldTime=Mathf.Max(0,clock-pressTime);Power=ChargePower(heldTime);}
        float anim;
        if(Lesson==G.Serve)anim=Mathf.Min(clock,releaseAt);
        else if(clock<=contactAt)anim=Mathf.Clamp01((clock-receiverStart)/(receiverEnd-receiverStart))*VolleyballGesturePreview.TrainingHit(Lesson);
        else anim=VolleyballGesturePreview.TrainingHit(Lesson)+(clock-contactAt);
        if(Lesson==G.Bump)anim=handsReady?Mathf.Min(anim,Mathf.Max(0,clock-handsRaisedAt)*5f):0;
        preview.AdvanceTraining(anim);
        if(Lesson==G.Bump&&opponent){opponent.Pose(Mathf.Min(clock,.99f));}
        if(Lesson!=G.Serve&&clock<contactAt){
            Vector3 p;
            if(Lesson==G.Bump&&clock<windup){
                if(clock<.30f)p=opponent?opponent.LeftPalm:tossStart;
                else p=LessonFlight.To(tossStart,opponentStrike,.55f).At(clock-.30f);
            }else{
                float u=Mathf.Clamp01((clock-receiverStart)/(receiverEnd-receiverStart));
                p=incomingPath.At(u*incomingTime);
            }
            preview.SetTrainingBall(p,clock<windup?Quaternion.Euler(clock*35f,clock*22f,0):incomingPath.RotationAt(Mathf.Max(0,clock-receiverStart)));
        }else if(Lesson!=G.Serve&&clock<=releaseAt){
            // During the cushion, the approaching ball reaches the planted player's hands.
            bool canReach=pressed&&AccurateTiming(pressTime,cue,Difficulty)&&Vector3.Distance(preview.TrainingContact,actualContact)<=PositionTolerance(Difficulty)&&handsReady;
            Vector3 target=canReach?Vector3.Lerp(actualContact,preview.TrainingExit,Mathf.Clamp01((clock-contactAt)/(releaseAt-contactAt))):actualContact+Vector3.forward*(-Sign*(clock-contactAt)*3f);
            preview.SetTrainingBall(target,Quaternion.identity);
        }
        if(clock>=releaseAt)ReleaseAttempt();
    }
    void ReleaseAttempt(){
        if(charging){heldTime=Mathf.Max(0,releaseAt-pressTime);charging=false;}
        Power=ChargePower(heldTime);
        bool inTime=pressed&&AccurateTiming(pressTime,cue,Difficulty);
        bool positioned=Lesson==G.Serve?Mathf.Abs(player.transform.position.x)<=4.0f&&Sign*player.transform.position.z<=-8f:
            Vector3.Distance(preview.TrainingContact,actualContact)<=PositionTolerance(Difficulty);
        validContact=inTime&&positioned&&handsReady&&(Lesson!=G.Bump||contactAt-handsRaisedAt>=.20f);
        hasTechniqueEvaluation=false;
        if(Lesson==G.Bump||Lesson==G.Set||Lesson==G.Attack){
            var contactEvent=new VolleyballTrainer.Technique.TechniqueContactEvent{
                action=Lesson==G.Bump?VolleyballTrainer.Technique.TechniqueAction.ForearmPass:Lesson==G.Set?VolleyballTrainer.Technique.TechniqueAction.OverheadSet:VolleyballTrainer.Technique.TechniqueAction.Attack,
                timestamp=Time.timeAsDouble,
                ballPosition=preview.TrainingContact,
                ballVelocity=Vector3.zero,
                handPosition=preview.TrainingContact,
                handVelocity=eyes.forward*Mathf.Lerp(.25f,2.5f,Power),
                handNormal=Vector3.up,
                contactHeight=preview.TrainingContact.y,
                timingErrorSeconds=TimingError,
                squatDepth=0f,
                confidence=0f, // No live tracking: never report simulated data as measured technique.
                contactDetected=validContact,
                contactOnForearms=Lesson==G.Bump&&handsReady
            };
            lastTechniqueEvaluation=Lesson==G.Bump
                ?VolleyballTrainer.Technique.TechniqueContactEvaluator.EvaluateForearmPass(contactEvent)
                :Lesson==G.Set?VolleyballTrainer.Technique.TechniqueContactEvaluator.EvaluateOverheadSet(contactEvent):VolleyballTrainer.Technique.TechniqueContactEvaluator.EvaluateAttack(contactEvent);
            if(Lesson==G.Bump)techniqueStats.Record(lastTechniqueEvaluation);
            else if(Lesson==G.Set)setTechniqueStats.Record(lastTechniqueEvaluation); else attackTechniqueStats.Record(lastTechniqueEvaluation);
            hasTechniqueEvaluation=true;
        }
        // Hold duration alters launch velocity; gaze determines yaw and elevation.
        Vector3 dir=Vector3.ProjectOnPlane(eyes.forward,Vector3.up).normalized;if(dir.sqrMagnitude<.01f)dir=player.transform.forward;
        if(validContact){
            impactBall=preview.TrainingExit;float timing=Mathf.Clamp(TimingError/window,-1f,1f);
            dir=Quaternion.Euler(0,timing*(Difficulty==1?3f:Difficulty==2?5f:8f),0)*dir;
            flight=MakeHitFlight(impactBall,dir,Power);flightDuration=FlightResultTime(flight);
        }else{
            Message=!positioned?"Не вышел к мячу / заступ":!handsReady?"Руки не готовы":!pressed?"Пропущен удар":"Неверный момент нажатия";
            impactBall=Lesson==G.Serve?preview.TrainingContact:actualContact;
            flight=new LessonFlight{start=impactBall,velocity=Lesson==G.Serve?Vector3.zero:Vector3.forward*(-Sign*3.4f)+Vector3.down*.5f};
            flightDuration=Mathf.Max(.10f,flight.DescendingAt(Radius));
        }
        float resultTime=flightDuration;

        uint seed=(uint)attempts;
        Vector3 spin=validContact?Vector3.right*(Lesson==G.Serve?2f+Power*12f:Lesson==G.Set?1.5f:3.0f)*Sign+Vector3.up*Mathf.Clamp(TimingError*12f,-5f,5f):Vector3.zero;
        var launch=validContact?VolleyballBallIntegrator.To(flight.start,flight.At(resultTime),resultTime,spin,seed):new VolleyballBallState(flight.start,flight.velocity,Vector3.zero);
        if(validContact){
            Vector3 approach=Lesson==G.Serve?Vector3.down*1.1f:VolleyballBallIntegrator.At(incomingLaunch,incomingTime,(uint)attempts+1000u).Velocity;
            var before=new VolleyballBallState(launch.Position,approach,Vector3.zero);
            var kind=Lesson==G.Serve?VolleyballContactKind.ServePalm:Lesson==G.Set?VolleyballContactKind.SetFingers:VolleyballContactKind.BumpForearms;
            launch=VolleyballBallIntegrator.Strike(before,launch.Velocity,spin,kind);
        }
        netPath=LessonNetPath.SolveIntegrated(launch,seed);
        resultTime=Lesson==G.Serve||!validContact?netPath.LandingTime:netPath.DescendingAtHeight(2.45f);
        flightDuration=netPath.Duration;flightEnd=Lesson==G.Serve||!validContact?netPath.LandingPoint:netPath.At(resultTime);

        bool side=Lesson==G.Serve?Sign*flightEnd.z>0&&Sign*flightEnd.z<=8f:Sign*flightEnd.z<0&&Mathf.Abs(flightEnd.z)<=8f;
        bool zone=Vector2.Distance(new Vector2(flightEnd.x,flightEnd.z),new Vector2(Target.x,Target.z))<=TargetRadius(Difficulty);
        // A serve grazing the top tape can still be valid if its real landing is in the target.
        plannedSuccess=validContact&&(!netPath.HitMesh||Lesson!=G.Serve&&netPath.Contacts[0].time>resultTime)&&side&&Mathf.Abs(flightEnd.x)<=4f&&zone&&(Lesson==G.Serve?netPath.CrossedAboveNet(Sign):flightEnd.y>2.3f);
        if(netPath.HitNet)Message=plannedSuccess?"Касание сетки — мяч в цели!":netPath.HitMesh?"Отскок от сетки":"Касание края сетки";
        else if(validContact)Message=plannedSuccess?"Точно в цель!":!side||Mathf.Abs(flightEnd.x)>4f?"Аут / неверная сторона":"Мимо целевой зоны";
        if((Lesson==G.Bump||Lesson==G.Set)&&hasTechniqueEvaluation&&lastTechniqueEvaluation.Feedback.IsEvaluable&&
            lastTechniqueEvaluation.Feedback.PrimaryError!=VolleyballTrainer.Technique.TechniqueError.None)
            Message += " · " + lastTechniqueEvaluation.Feedback.Message;
        flightClock=0;State=Round.Flight;
    }
    LessonFlight MakeHitFlight(Vector3 origin,Vector3 direction,float power){
        float lookPitch=Mathf.Asin(Mathf.Clamp(eyes.forward.y,-1,1))*Mathf.Rad2Deg;
        if(Lesson==G.Serve){
            float speed=Mathf.Lerp(10.2f,17.4f,power),angle=Mathf.Clamp(20f+lookPitch*.36f,11f,35f)*Mathf.Deg2Rad;
            return new LessonFlight{start=origin,velocity=direction*(speed*Mathf.Cos(angle))+Vector3.up*(speed*Mathf.Sin(angle))};
        }
        float forward=Mathf.Lerp(2.6f,6.2f,power),up=Mathf.Lerp(4.4f,6.4f,power)+Mathf.Clamp(lookPitch*.025f,-.5f,1.0f);
        return new LessonFlight{start=origin,velocity=direction*forward+Vector3.up*up};
    }
    float FlightResultTime(LessonFlight f){
        float t=Lesson==G.Serve?f.DescendingAt(Radius):f.DescendingAt(2.45f);
        return Mathf.Max(.12f,t>.10f?t:f.DescendingAt(Radius));
    }
    void StepFlight(float dt){
        flightClock=Mathf.Min(flightDuration,flightClock+dt);
        if(validContact)preview.AdvanceTraining(VolleyballGesturePreview.TrainingRelease(Lesson)+flightClock);
        else preview.AdvanceTraining(0);
        preview.SetTrainingBall(netPath.At(flightClock),netPath.RotationAt(flightClock));
        if(flightClock>=flightDuration-.001f){Score.Record(plannedSuccess);feedback=0;State=Round.Feedback;Message=(plannedSuccess?"+1  ":"Ошибка  ")+Message;}
    }
    void BuildMarkers(){
        Shader shader=Shader.Find("Universal Render Pipeline/Unlit");if(!shader)shader=Shader.Find("Sprites/Default");
        Material Mat(Color c){var m=new Material(shader);m.color=c;if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",c);return m;}
        targetMat=Mat(new Color(.2f,.85f,.95f));incomingMat=Mat(new Color(.25f,.9f,.28f));aimMat=Mat(new Color(1f,.68f,.08f));
        LineRenderer Ring(string name,Material m){var o=new GameObject(name);o.transform.SetParent(transform.parent,false);var l=o.AddComponent<LineRenderer>();l.useWorldSpace=true;l.loop=true;l.positionCount=48;l.widthMultiplier=.035f;l.sharedMaterial=m;l.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;return l;}
        targetRing=Ring("Lesson target",targetMat);incomingRing=Ring("Lesson position",incomingMat);aimRing=Ring("Lesson gaze aim",aimMat);SetMarkerVisible(false);
    }
    void SetMarkerVisible(bool value){if(targetRing)targetRing.enabled=value;if(incomingRing)incomingRing.enabled=value;if(aimRing)aimRing.enabled=value;}
    void DrawRing(LineRenderer l,Vector3 c,float radius){if(!l)return;for(int i=0;i<48;i++){float a=i*2*Mathf.PI/48;l.SetPosition(i,new Vector3(c.x+radius*Mathf.Cos(a),.035f,c.z+radius*Mathf.Sin(a)));}}
    void UpdateMarkers(){
        if(!targetRing||!TrainingActive||State==Round.Completed)return;
        targetRing.enabled=true;DrawRing(targetRing,Target,TargetRadius(Difficulty));incomingRing.enabled=Lesson!=G.Serve;DrawRing(incomingRing,IncomingStation,PositionTolerance(Difficulty));
        aimRing.enabled=State==Round.Ready||State==Round.Approach;Vector3 forward=Vector3.ProjectOnPlane(eyes.forward,Vector3.up).normalized;
        Vector3 origin=State==Round.Approach?preview.TrainingExit:eyes.position+forward*.3f+Vector3.up*(Lesson==G.Serve?.30f:Lesson==G.Set?.30f:-.25f);
        if(!aimRing.enabled||Time.unscaledTime<nextAimUpdate)return;
        nextAimUpdate=Time.unscaledTime+.08f;
        float power=pressed?Power:.50f;var predicted=MakeHitFlight(origin,forward,power);float t=FlightResultTime(predicted);
        Vector3 spin=Vector3.right*(Lesson==G.Serve?2f+power*12f:Lesson==G.Set?1.5f:3f)*Sign;
        var path=LessonNetPath.SolveIntegrated(VolleyballBallIntegrator.To(origin,predicted.At(t),t,spin,(uint)Mathf.Max(1,attempts)),(uint)Mathf.Max(1,attempts));
        Vector3 aim=Lesson==G.Serve?path.LandingPoint:path.At(path.DescendingAtHeight(2.45f));DrawRing(aimRing,aim,.30f);
    }
    void DrawHelp(float scale){
        float right=Screen.width/scale;
        float panelWidth=335f,x=right-panelWidth-16;
        if(GUI.Button(new Rect(right-260,12,244,34),HelpVisible?"Убрать подсказки [H]":"Показать подсказки [H]",helpButton))ToggleHelp();
        if(!HelpVisible)return;
        GUI.Box(new Rect(x,52,panelWidth,255),"");
        GUI.Label(new Rect(x+12,57,panelWidth-24,28),"УПРАВЛЕНИЕ",title);
        string body;
        if(Lesson==G.Serve)body="СТРЕЛКИ / WASD — выбери место за линией.\nМЫШЬ — наведи взгляд на целевую зону.\nЛКМ — подбросить мяч.\nПКМ — нажми в зелёный момент «СЕЙЧАС».\nУдерживай ПКМ: чем дольше, тем сильнее удар. Отпусти до контакта.";
        else if(Lesson==G.Set)body="СТРЕЛКИ / WASD — выйди в зелёную зону.\nМЫШЬ — повернись, куда надо отдать пас.\nМяч подаётся автоматически.\nЛКМ — нажми в момент «СЕЙЧАС».\nДержи ЛКМ для силы, отпусти до выпуска.";
        else if(Lesson==G.Attack)body="Атака: экспериментальный режим.\nВиртуальный прыжок и камера ещё не подключены.\nЭтот режим не оценивает реальную технику.";
        else body="СТРЕЛКИ / WASD — выйди к мячу.\nМЫШЬ — наведи взгляд туда, куда отбить.\nЛКМ — заранее выставь руки.\nПКМ — нажми в момент «СЕЙЧАС».\nДлительность ПКМ задаёт силу приёма.";
        GUI.Label(new Rect(x+12,88,panelWidth-24,145),body,helpText);
        string tier=Difficulty==1?"1: мяч прямо на тебя, медленно":Difficulty==2?"2: один шаг, быстрее":"3: несколько шагов, точный тайминг";
        if(Lesson==G.Serve)tier=Difficulty==1?"1: большая цель, мягкий тайминг":Difficulty==2?"2: меньше цель, точнее удар":"3: малая цель, строгий тайминг";
        GUI.Label(new Rect(x+12,235,panelWidth-24,31),tier,helpText);
        GUI.Label(new Rect(x+12,278,panelWidth-24,22),"H — скрыть · Tab — освободить курсор",small);
    }
    void DrawTechniqueSummary(float top)
    {
        if(string.IsNullOrEmpty(techniqueSummary))return;
        float panelWidth=335f;
        GUI.Box(new Rect(16,top,panelWidth,148),"");
        GUI.Label(new Rect(27,top+6,panelWidth-22,22),"ИТОГ УРОКА",title);
        GUI.Label(new Rect(27,top+33,panelWidth-22,108),techniqueSummary,helpText);
    }

    void DrawTechniqueFeedback(float top)
    {
        float panelWidth=335f;
        GUI.Box(new Rect(16,top,panelWidth,166),"");
        GUI.Label(new Rect(27,top+6,panelWidth-22,22),"ТЕХНИКА",title);
        var contact=lastTechniqueEvaluation.Contact;
        var feedback=lastTechniqueEvaluation.Feedback;
        if(contact.confidence<=0f){
            GUI.Label(new Rect(27,top+31,panelWidth-22,70),"Камера не подключена. Оценка техники недоступна.",helpText);
            return;
        }
        string metrics=string.Format(
            "Timing: {0:+0.000;-0.000;0.000} s   Высота: {1:0.00} м\nСкорость руки: {2:0.00} м/с   Присед: {3:0.00} м",
            contact.timingErrorSeconds,
            contact.contactHeight,
            contact.handVelocity.magnitude,
            contact.squatDepth);
        GUI.Label(new Rect(27,top+31,panelWidth-22,40),metrics,small);
        if(!feedback.IsEvaluable){
            GUI.Label(new Rect(27,top+75,panelWidth-22,22),"Оценка: недостаточно данных",label);
            GUI.Label(new Rect(27,top+101,panelWidth-22,52),feedback.Message,helpText);
            return;
        }
        string status=feedback.PrimaryError==VolleyballTrainer.Technique.TechniqueError.None
            ?"✓ Техника выглядит корректно"
            :"Ошибка: "+feedback.Message;
        GUI.Label(new Rect(27,top+75,panelWidth-22,24),status,label);
        GUI.Label(new Rect(27,top+101,panelWidth-22,52),"Исправление: "+feedback.Correction,helpText);
    }
    void OnGUI(){
        if(title==null){title=new GUIStyle(GUI.skin.label){fontSize=22,fontStyle=FontStyle.Bold};title.normal.textColor=Color.white;label=new GUIStyle(GUI.skin.label){fontSize=14};label.normal.textColor=Color.white;large=new GUIStyle(GUI.skin.label){fontSize=32,fontStyle=FontStyle.Bold};large.normal.textColor=Color.white;small=new GUIStyle(GUI.skin.label){fontSize=12};small.normal.textColor=Color.white;helpText=new GUIStyle(GUI.skin.label){fontSize=14,wordWrap=true};helpText.normal.textColor=Color.white;helpButton=new GUIStyle(GUI.skin.button);Font f=Resources.Load<Font>("Fonts/NotoSans-Regular");if(f!=null){title.font=label.font=large.font=small.font=helpText.font=helpButton.font=f;}}
        float width=350,scale=Mathf.Clamp(Screen.width/1600f,.85f,1.15f);Matrix4x4 old=GUI.matrix;GUI.matrix=Matrix4x4.TRS(Vector3.zero,Quaternion.identity,new Vector3(scale,scale,1));
        float bottom=Screen.height/scale;
        if(State==Round.Menu){
            GUI.Box(new Rect(16,bottom-143,width,127),"");GUI.Label(new Rect(27,bottom-138,width,28),"VOLLEYBALL TRAINER",title);
            GUI.Label(new Rect(27,bottom-104,width,22),"1 Подача  •  2 Пас  •  3 Приём",label);
            GUI.Label(new Rect(27,bottom-81,width,22),"Shift + 1/2/3 — демонстрации техники",small);
            GUI.Label(new Rect(27,bottom-57,width,22),"Стрелки/WASD — движение · мышь — взгляд",small);
        }else{
            float y=bottom-168;GUI.Box(new Rect(16,y,width,152),"");
            string lesson=Lesson==G.Serve?"ПОДАЧА":Lesson==G.Set?"ВЕРХНИЙ ПАС":Lesson==G.Attack?"АТАКА — ПРОТОТИП":"ПРИЁМ ПОДАЧИ";
            GUI.Label(new Rect(27,y+4,290,27),lesson+" · "+Difficulty+"/3",title);
            GUI.Label(new Rect(27,y+32,300,38),Score.Good+" : "+Score.Bad+"  / 15",large);
            string hint=Lesson==G.Serve?"ЛКМ подброс · ПКМ удар":Lesson==G.Set?"ЛКМ пас · удержание = сила":"ЛКМ руки · ПКМ приём";
            GUI.Label(new Rect(28,y+75,320,20),hint,label);
            if(State==Round.Approach){
                string now=clock>=cue-window&&clock<=cue+window?"СЕЙЧАС":clock<cue-window?"Подготовься":"Контакт";
                GUI.Label(new Rect(28,y+95,315,20),now+" · Сила "+Mathf.RoundToInt(Power*100)+"%",label);
                GUI.Box(new Rect(28,y+117,293,8),"");Color c=GUI.color;GUI.color=new Color(.2f,.9f,.5f);GUI.DrawTexture(new Rect(29,y+118,291*Power,6),Texture2D.whiteTexture);GUI.color=c;
            }else GUI.Label(new Rect(28,y+95,320,23),Message,label);
            if((State==Round.Feedback&&waitingForNextAction||State==Round.Completed)&&GUI.Button(new Rect(28,y+120,220,30),
                State==Round.Completed?"Повторить урок":"Следующее действие",helpButton))NextAction();
            GUI.Label(new Rect(28,y+154,320,20),"F1–F3 сложность · Enter повтор",small);
            if(State==Round.Completed&&!string.IsNullOrEmpty(techniqueSummary))
                DrawTechniqueSummary(Mathf.Max(12,y-156));
            else if((Lesson==G.Bump||Lesson==G.Set||Lesson==G.Attack)&&State==Round.Feedback&&hasTechniqueEvaluation)
                DrawTechniqueFeedback(Mathf.Max(12,y-174));
        }
        if(TrainingActive)DrawHelp(scale);
        if(TrainingActive){GUI.color=Color.white;float cx=Screen.width/scale*.5f,cy=Screen.height/scale*.5f;GUI.DrawTexture(new Rect(cx-6,cy,12,1),Texture2D.whiteTexture);GUI.DrawTexture(new Rect(cx,cy-6,1,12),Texture2D.whiteTexture);}
        if(TrainingActive&&Application.platform==RuntimePlatform.WebGLPlayer&&Cursor.lockState!=CursorLockMode.Locked&&!player.LessonUiCursor){GUI.Box(new Rect(Screen.width/scale*.5f-220,12,440,45),"");GUI.Label(new Rect(Screen.width/scale*.5f-208,19,416,28),"Щёлкни в поле для захвата мыши / Click to play",label);}
        GUI.matrix=old;
    }
    void OnDestroy(){if(targetMat)Destroy(targetMat);if(incomingMat)Destroy(incomingMat);if(aimMat)Destroy(aimMat);}
}