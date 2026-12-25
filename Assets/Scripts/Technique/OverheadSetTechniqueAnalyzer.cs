using UnityEngine;

namespace VolleyballTrainer.Technique
{
    public static class OverheadSetTechniqueAnalyzer
    {
        public readonly struct Observation
        {
            public readonly float contactHeight;
            public readonly float timingErrorSeconds;
            public readonly float handSeparationMeters;
            public readonly float symmetryErrorMeters;
            public readonly float wristSpeed;
            public readonly bool fingertipContact;
            public readonly float handConfidence;
            public readonly float bodyConfidence;

            public Observation(float contactHeight, float timingErrorSeconds,
                float handSeparationMeters, float symmetryErrorMeters, float wristSpeed,
                bool fingertipContact, float handConfidence, float bodyConfidence)
            {
                this.contactHeight = contactHeight;
                this.timingErrorSeconds = timingErrorSeconds;
                this.handSeparationMeters = handSeparationMeters;
                this.symmetryErrorMeters = symmetryErrorMeters;
                this.wristSpeed = wristSpeed;
                this.fingertipContact = fingertipContact;
                this.handConfidence = handConfidence;
                this.bodyConfidence = bodyConfidence;
            }
        }

        public static TechniqueFeedback Analyze(Observation o)
        {
            if (o.handConfidence < .65f || o.bodyConfidence < .65f)
                return TechniqueFeedback.NotEvaluable("Камера неуверенно видела руки или корпус.");

            if (o.contactHeight < 1.65f)
                return Feedback(TechniqueError.SetHandsTooLow,
                    "Руки были слишком низко для верхней передачи.",
                    "Подними кисти над лбом до прихода мяча.");

            if (o.handSeparationMeters > .42f)
                return Feedback(TechniqueError.SetHandsTooSeparated,
                    "Окно передачи слишком широкое.",
                    "Сведи большие и указательные пальцы, сохрани мягкое окно.");

            if (o.symmetryErrorMeters > .18f)
                return Feedback(TechniqueError.SetHandsAsymmetric,
                    "Руки сработали несимметрично.",
                    "Работай обеими руками одновременно.");

            if (!o.fingertipContact)
                return Feedback(TechniqueError.SetContactOnPalms,
                    "Контакт выполнен ладонями.",
                    "Принимай мяч подушечками пальцев, не прижимай его ладонями.");

            if (o.timingErrorSeconds > .12f)
                return Feedback(TechniqueError.ContactTooLate,
                    "Ты опоздал с верхней передачей.",
                    "Начни движение кистей раньше и выйди под мяч.");

            if (o.timingErrorSeconds < -.12f)
                return Feedback(TechniqueError.ContactTooEarly,
                    "Ты начал передачу слишком рано.",
                    "Сохрани форму рук и дождись мяча.");

            if (o.wristSpeed > 2.4f)
                return Feedback(TechniqueError.ExcessiveArmSwing,
                    "Слишком резкое движение руками.",
                    "Направляй мяч пальцами и ногами, без сильного маха.");

            return new TechniqueFeedback(TechniqueError.None, TechniqueError.None,
                "Техника верхней передачи выглядит корректно.",
                "Сохрани окно рук и мягко выпусти мяч в цель.", true);
        }

        static TechniqueFeedback Feedback(TechniqueError error, string message, string correction)
        {
            return new TechniqueFeedback(error, TechniqueError.None, message, correction, true);
        }
    }
}