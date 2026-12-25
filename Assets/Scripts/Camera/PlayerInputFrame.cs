using System;
using UnityEngine;

namespace VolleyballTrainer.CameraInput
{
    /// <summary>Normalized player observation shared by synthetic input and future camera tracking.</summary>
    [Serializable]
    public struct PlayerInputFrame
    {
        public double timestamp;
        public Vector3 leftWrist;
        public Vector3 rightWrist;
        public Vector3 leftElbow;
        public Vector3 rightElbow;
        public Vector3 shoulderCenter;
        public Vector3 hipCenter;
        public float squatDepth;
        public float handConfidence;
        public float bodyConfidence;
        public bool isTracked;

        public Vector3 PlatformCenter => (leftWrist + rightWrist) * 0.5f;
        public Vector3 PlatformDirection
        {
            get
            {
                var axis = rightWrist - leftWrist;
                return axis.sqrMagnitude > 1e-6f ? axis.normalized : Vector3.right;
            }
        }

        public static PlayerInputFrame Untracked(double timestamp)
        {
            return new PlayerInputFrame
            {
                timestamp = timestamp,
                handConfidence = 0f,
                bodyConfidence = 0f,
                isTracked = false
            };
        }
    }
}