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

    void FixedUpdate()
    {
        if (!initialized || !simulate || Paused) return;
        previousPosition = state.Position;
        state = VolleyballBallIntegrator.StepFixed(state, fixedStep, substeps, floatSeed);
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