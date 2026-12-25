using UnityEngine;

namespace VolleyballTrainer.CameraInput
{
    public interface IPlayerInputSource
    {
        bool TryGetLatest(out PlayerInputFrame frame);
    }

    /// <summary>Deterministic input source for editor previews and automated tests.</summary>
    public sealed class SyntheticPlayerInputSource : IPlayerInputSource
    {
        private PlayerInputFrame frame;

        public SyntheticPlayerInputSource(PlayerInputFrame initial)
        {
            frame = initial;
        }

        public void SetFrame(PlayerInputFrame next)
        {
            frame = next;
        }

        public bool TryGetLatest(out PlayerInputFrame latest)
        {
            latest = frame;
            return frame.isTracked;
        }
    }

    public sealed class PlayerInputFrameBehaviour : MonoBehaviour, IPlayerInputSource
    {
        [SerializeField] private bool tracked = true;
        [SerializeField] private float handConfidence = 1f;
        [SerializeField] private float bodyConfidence = 1f;
        [SerializeField] private Vector3 leftWrist = new(-0.15f, 1.0f, 0f);
        [SerializeField] private Vector3 rightWrist = new(0.15f, 1.0f, 0f);
        [SerializeField] private Vector3 shoulderCenter = new(0f, 1.55f, 0f);
        [SerializeField] private Vector3 hipCenter = new(0f, 0.95f, 0f);
        [SerializeField] private float squatDepth;

        public bool TryGetLatest(out PlayerInputFrame frame)
        {
            frame = new PlayerInputFrame
            {
                timestamp = Time.timeAsDouble,
                leftWrist = leftWrist,
                rightWrist = rightWrist,
                shoulderCenter = shoulderCenter,
                hipCenter = hipCenter,
                squatDepth = squatDepth,
                handConfidence = handConfidence,
                bodyConfidence = bodyConfidence,
                isTracked = tracked
            };
            return tracked;
        }
    }
}