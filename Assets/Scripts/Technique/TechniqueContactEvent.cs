using System;
using UnityEngine;

namespace VolleyballTrainer.Technique
{
    public enum TechniqueAction
    {
        Serve,
        ForearmPass,
        OverheadSet,
        Attack,
        Block
    }

    [Serializable]
    public struct TechniqueContactEvent
    {
        public TechniqueAction action;
        public double timestamp;
        public Vector3 ballPosition;
        public Vector3 ballVelocity;
        public Vector3 handPosition;
        public Vector3 handVelocity;
        public Vector3 handNormal;
        public float contactHeight;
        public float timingErrorSeconds;
        public float squatDepth;
        public float confidence;
        public bool contactDetected;
        public bool contactOnForearms;

        public static TechniqueContactEvent Missed(
            TechniqueAction action,
            double timestamp,
            Vector3 ballPosition,
            float confidence)
        {
            return new TechniqueContactEvent
            {
                action = action,
                timestamp = timestamp,
                ballPosition = ballPosition,
                confidence = confidence,
                contactDetected = false
            };
        }
    }

    public readonly struct TechniqueEvaluation
    {
        public readonly TechniqueContactEvent Contact;
        public readonly TechniqueFeedback Feedback;

        public TechniqueEvaluation(
            TechniqueContactEvent contact,
            TechniqueFeedback feedback)
        {
            Contact = contact;
            Feedback = feedback;
        }
    }
}