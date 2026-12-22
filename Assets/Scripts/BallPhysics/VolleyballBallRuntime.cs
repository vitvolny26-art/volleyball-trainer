using UnityEngine;

/// Thin Unity adapter for the pure BALL002 integrator.
/// Attach to a ball visual; gameplay code can own the state through Launch/ResetBall.
[DefaultExecutionOrder(40)]
public sealed class VolleyballBallRuntime : MonoBehaviour
{
    [SerializeField] float fixedStep = 1f / 60f;
    [SerializeField] int substeps = 2;
    [SerializeField] uint floatSeed = 1;
    [SerializeField] bool simulate = true;
    [SerializeField] bool stopOnFloor = true;
    [SerializeField] float floorY = 0.105f;

    VolleyballBallState state;
    Vector3 previousPosition;
    bool initialized;

    public VolleyballBallState State => state;
    public bool Paused { get; private set; }

    void Awake() => ResetBall(transform.position, Vector3.zero, Vector3.zero);

    public void ResetBall(Vector3 position, Vector3 velocity, Vector3 angularVelocity)
    {
        state = new VolleyballBallState(position, velocity, angularVelocity);
        previousPosition = position;
        transform.SetPositionAndRotation(position, Quaternion.identity);
        initialized = true;
    }

    public void Launch(Vector3 position, Vector3 velocity, Vector3 angularVelocity, uint seed = 0)
    {
        floatSeed = seed;
        ResetBall(position, velocity, angularVelocity);
        simulate = true;
        Paused = false;
    }

    public void SetPaused(bool paused) => Paused = paused;

    public void ResolveContact(Vector3 point, Vector3 normal, Vector3 surfaceVelocity,
        VolleyballContactKind kind, float restitutionOverride = -1f, float frictionOverride = -1f)
    {
        var contact = VolleyballBallContactSolver.ForHand(point, normal, surfaceVelocity, kind);
        if (restitutionOverride >= 0f) contact.Restitution = restitutionOverride;
        if (frictionOverride >= 0f) contact.Friction = frictionOverride;
        state = VolleyballBallContactSolver.Resolve(state, contact, fixedStep);
    }

    public void ResolveFloorContact()
    {
        var contact = VolleyballBallContactSolver.Floor(state.Position, Vector3.up);
        state = VolleyballBallContactSolver.Resolve(state, contact, fixedStep);
        state.Position = new Vector3(state.Position.x, floorY, state.Position.z);
        if (stopOnFloor && Mathf.Abs(state.Velocity.y) < .35f) {
            state.Velocity = new Vector3(state.Velocity.x * .35f, 0f, state.Velocity.z * .35f);
            state.AngularVelocity *= .4f;
            simulate = false;
        }
    }

    void FixedUpdate()
    {
        if (!initialized || !simulate || Paused) return;
        previousPosition = state.Position;
        state = VolleyballBallIntegrator.StepFixed(state, fixedStep, substeps, floatSeed);
        if (state.Position.y <= floorY) ResolveFloorContact();
    }

    void Update()
    {
        if (!initialized) return;
        float alpha = fixedStep <= 0f ? 1f : Mathf.Clamp01(Time.fixedDeltaTime <= 0f ? 1f : (Time.time - Time.fixedTime) / Time.fixedDeltaTime);
        transform.position = Vector3.Lerp(previousPosition, state.Position, alpha);
        if (state.AngularVelocity.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.AngleAxis(state.AngularVelocity.magnitude * Time.deltaTime * Mathf.Rad2Deg, state.AngularVelocity.normalized) * transform.rotation;
    }
}