using UnityEngine;
using VolleyballTrainer.CameraInput;

namespace VolleyballTrainer.Technique
{
    /// <summary>
    /// Deterministic first-pass analyzer for forearm reception.
    /// It evaluates observations; it does not own ball physics, scoring or UI.
    /// </summary>
    public static class ForearmPassTechniqueAnalyzer
    {
        public readonly struct Observation
        {
            public readonly float contactHeight;
            public readonly float platformAngleDegrees;
            public readonly float contactTimingErrorSeconds;
            public readonly float squatDepth;
            public readonly float handSeparationMeters;
            public readonly bool contactOnForearms;
            public readonly float armSwingSpeed;
            public readonly float handConfidence;
            public readonly float bodyConfidence;

            public Observation(
                float contactHeight,
                float platformAngleDegrees,
                float contactTimingErrorSeconds,
                float squatDepth,
                float handSeparationMeters,
                bool contactOnForearms,
                float armSwingSpeed,
                float handConfidence,
                float bodyConfidence)
            {
                this.contactHeight = contactHeight;
                this.platformAngleDegrees = platformAngleDegrees;
                this.contactTimingErrorSeconds = contactTimingErrorSeconds;
                this.squatDepth = squatDepth;
                this.handSeparationMeters = handSeparationMeters;
                this.contactOnForearms = contactOnForearms;
                this.armSwingSpeed = armSwingSpeed;
                this.handConfidence = handConfidence;
                this.bodyConfidence = bodyConfidence;
            }
        }

        public static TechniqueFeedback Analyze(Observation o)
        {
            if (o.handConfidence < 0.65f || o.bodyConfidence < 0.65f)
                return TechniqueFeedback.NotEvaluable("Камера неуверенно видела руки или корпус.");

            if (o.handSeparationMeters > 0.12f)
                return Feedback(TechniqueError.HandsSeparated,
                    "Руки разошлись в момент приёма.",
                    "Соедини предплечья заранее и удерживай единую платформу.");

            if (!o.contactOnForearms)
                return Feedback(TechniqueError.ContactOutsideForearms,
                    "Контакт произошёл не предплечьями.",
                    "Поверни платформу и принимай мяч средней частью предплечий.");

            if (o.contactTimingErrorSeconds > 0.12f)
                return Feedback(TechniqueError.ContactTooLate,
                    "Ты опоздал с контактом.",
                    "Начни формировать платформу раньше и выйди под мяч.");

            if (o.contactTimingErrorSeconds < -0.12f)
                return Feedback(TechniqueError.ContactTooEarly,
                    "Ты замахнулся слишком рано.",
                    "Сохрани готовую платформу и дождись мяча без резкого маха.");

            if (o.contactHeight < 0.65f)
                return Feedback(TechniqueError.ContactTooLow,
                    "Точка контакта слишком низкая.",
                    "Присядь заранее и удерживай платформу перед корпусом.");

            if (o.contactHeight > 1.15f)
                return Feedback(TechniqueError.ContactTooHigh,
                    "Точка контакта слишком высокая для нижнего приёма.",
                    "Сделай контакт ниже плеч и используй предплечья.");

            if (o.platformAngleDegrees > 35f)
                return Feedback(TechniqueError.PlatformTooVertical,
                    "Платформа слишком вертикальная.",
                    "Наклони предплечья в сторону выбранной цели.");

            if (o.squatDepth < 0.08f && o.contactHeight < 0.85f)
                return Feedback(TechniqueError.InsufficientSquat,
                    "Недостаточный присед под низкий мяч.",
                    "Согни колени и опустись корпусом, не делай большой мах руками.");

            if (o.armSwingSpeed > 2.5f)
                return Feedback(TechniqueError.ExcessiveArmSwing,
                    "Слишком сильный мах руками.",
                    "Стабилизируй платформу и направь мяч корпусом и углом предплечий.");

            return new TechniqueFeedback(
                TechniqueError.None,
                TechniqueError.None,
                "Техника приёма выглядит корректно.",
                "Сохрани положение платформы и направление в цель.",
                true);
        }

        private static TechniqueFeedback Feedback(
            TechniqueError error,
            string message,
            string correction)
        {
            return new TechniqueFeedback(error, TechniqueError.None, message, correction, true);
        }

        public static TechniqueFeedback AnalyzeFrame(
            PlayerInputFrame frame,
            float contactHeight,
            float platformAngleDegrees,
            float contactTimingErrorSeconds,
            float squatDepth,
            float handSeparationMeters,
            bool contactOnForearms,
            float armSwingSpeed)
        {
            return Analyze(new Observation(
                contactHeight,
                platformAngleDegrees,
                contactTimingErrorSeconds,
                squatDepth,
                handSeparationMeters,
                contactOnForearms,
                armSwingSpeed,
                frame.handConfidence,
                frame.bodyConfidence));
        }
    }
}