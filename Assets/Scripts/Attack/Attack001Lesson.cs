using System;
using UnityEngine;

namespace VolleyballTrainer.Attack
{
    public enum AttackPhase
    {
        Ready,
        Feed,
        AutoPosition,
        VirtualJump,
        ContactWindow,
        FollowThrough,
        Result
    }

    [Serializable]
    public struct AttackLessonConfig
    {
        public float contactHeight;
        public float jumpDuration;
        public float contactWindowSeconds;
        public float maxPlayerOffset;
        public Vector3 target;
        public bool automaticPositioning;

        public static AttackLessonConfig Default => new AttackLessonConfig
        {
            contactHeight = 2.35f,
            jumpDuration = .48f,
            contactWindowSeconds = .16f,
            maxPlayerOffset = 2.5f,
            target = new Vector3(0f, .107f, -5.5f),
            automaticPositioning = true
        };
    }

    /// <summary>
    /// Camera-free ATTACK001 lesson state machine.
    /// It owns timing and virtual movement only; ball physics and technique analysis remain separate.
    /// </summary>
    public sealed class Attack001Lesson
    {
        public AttackPhase Phase { get; private set; } = AttackPhase.Ready;
        public float Clock { get; private set; }
        public float ContactTime { get; private set; }
        public Vector3 VirtualPlayerPosition { get; private set; }
        public Vector3 PredictedContactPoint { get; private set; }
        public bool ContactWindowOpen =>
            Phase == AttackPhase.ContactWindow;

        readonly AttackLessonConfig config;

        public Attack001Lesson(AttackLessonConfig config)
        {
            this.config = config;
        }

        public void Start(Vector3 playerPosition, Vector3 predictedContact)
        {
            Clock = 0f;
            VirtualPlayerPosition = playerPosition;
            PredictedContactPoint = predictedContact;
            ContactTime = .85f + config.jumpDuration;
            Phase = AttackPhase.Feed;
        }

        public void Tick(float deltaTime)
        {
            if (Phase == AttackPhase.Ready || Phase == AttackPhase.Result)
                return;

            Clock += Mathf.Max(0f, deltaTime);

            if (Clock < .55f)
            {
                Phase = AttackPhase.Feed;
                return;
            }

            if (Clock < .85f)
            {
                Phase = AttackPhase.AutoPosition;
                MoveVirtualPlayer(Mathf.Max(0f, deltaTime));
                return;
            }

            if (Clock < ContactTime)
            {
                Phase = AttackPhase.VirtualJump;
                MoveVirtualPlayer();
                return;
            }

            if (Clock < ContactTime + config.contactWindowSeconds)
            {
                Phase = AttackPhase.ContactWindow;
                return;
            }

            if (Clock < ContactTime + .40f)
            {
                Phase = AttackPhase.FollowThrough;
                return;
            }

            Phase = AttackPhase.Result;
        }

        public void RegisterHandStrike(Vector3 handPosition, Vector3 handVelocity)
        {
            if (Phase != AttackPhase.ContactWindow)
                return;

            // The event is consumed by the common TechniqueContactEvaluator.
            LastHandPosition = handPosition;
            LastHandVelocity = handVelocity;
        }

        public Vector3 LastHandPosition { get; private set; }
        public Vector3 LastHandVelocity { get; private set; }

        void MoveVirtualPlayer(float deltaTime)
        {
            if (!config.automaticPositioning)
                return;

            var desired = new Vector3(
                PredictedContactPoint.x,
                VirtualPlayerPosition.y,
                Mathf.Clamp(PredictedContactPoint.z,
                    VirtualPlayerPosition.z - config.maxPlayerOffset,
                    VirtualPlayerPosition.z + config.maxPlayerOffset));

            VirtualPlayerPosition = Vector3.MoveTowards(
                VirtualPlayerPosition,
                desired,
                4.0f * deltaTime);
        }
    }
}