using UnityEngine;

namespace VolleyballTrainer.CameraInput
{
    /// <summary>Computes a bounded virtual-player target; it never teleports or owns the lesson state.</summary>
    public static class PlayerAutoPositionPlanner
    {
        public static Vector3 PredictContact(
            Vector3 ballPosition,
            Vector3 ballVelocity,
            float contactHeight,
            float predictionSeconds,
            Vector3 gravity)
        {
            var t = Mathf.Max(0f, predictionSeconds);
            var predicted = ballPosition + ballVelocity * t + 0.5f * gravity * t * t;
            predicted.y = contactHeight;
            return predicted;
        }

        public static Vector3 ClampTarget(
            Vector3 current,
            Vector3 desired,
            Vector2 xLimits,
            Vector2 zLimits,
            float maxStep)
        {
            var target = new Vector3(
                Mathf.Clamp(desired.x, xLimits.x, xLimits.y),
                current.y,
                Mathf.Clamp(desired.z, zLimits.x, zLimits.y));

            var delta = target - current;
            if (maxStep > 0f && delta.magnitude > maxStep)
                target = current + delta.normalized * maxStep;

            return target;
        }
    }
}