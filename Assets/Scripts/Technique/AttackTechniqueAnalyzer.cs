using UnityEngine;

namespace VolleyballTrainer.Technique
{
    public static class AttackTechniqueAnalyzer
    {
        public readonly struct Observation
        {
            public readonly float contactHeight;
            public readonly float timingErrorSeconds;
            public readonly float swingSpeed;
            public readonly float elbowHeight;
            public readonly float wristLeadMeters;
            public readonly bool followThrough;
            public readonly float handConfidence;
            public readonly float bodyConfidence;

            public Observation(float contactHeight, float timingErrorSeconds,
                float swingSpeed, float elbowHeight, float wristLeadMeters,
                bool followThrough, float handConfidence, float bodyConfidence)
            {
                this.contactHeight = contactHeight;
                this.timingErrorSeconds = timingErrorSeconds;
                this.swingSpeed = swingSpeed;
                this.elbowHeight = elbowHeight;
                this.wristLeadMeters = wristLeadMeters;
                this.followThrough = followThrough;
                this.handConfidence = handConfidence;
                this.bodyConfidence = bodyConfidence;
            }
        }

        public static TechniqueFeedback Analyze(Observation o)
        {
            if (o.handConfidence < .65f || o.bodyConfidence < .65f)
                return TechniqueFeedback.NotEvaluable("Камера неуверенно видела замах или корпус.");

            if (o.contactHeight < 2.10f)
                return Feedback(TechniqueError.AttackContactTooLow,
                    "Точка атаки слишком низкая.",
                    "Выйди под мяч и выполняй контакт выше головы.");

            if (Mathf.Abs(o.timingErrorSeconds) > .14f)
                return Feedback(o.timingErrorSeconds > 0
                        ? TechniqueError.ContactTooLate
                        : TechniqueError.ContactTooEarly,
                    o.timingErrorSeconds > 0
                        ? "Ты опоздал с атакующим ударом."
                        : "Ты начал удар слишком рано.",
                    "Синхронизируй замах с виртуальным прыжком и точкой контакта.");

            if (o.elbowHeight < o.contactHeight - .25f)
                return Feedback(TechniqueError.AttackElbowTooLow,
                    "Локоть остался слишком низко.",
                    "Подними локоть выше плеча до момента удара.");

            if (o.wristLeadMeters < .02f)
                return Feedback(TechniqueError.AttackWristBehind,
                    "Кисть отстаёт от точки удара.",
                    "Выводи кисть вперёд и контактируй перед корпусом.");

            if (o.swingSpeed < 1.5f)
                return Feedback(TechniqueError.AttackSwingTooSlow,
                    "Недостаточная скорость замаха.",
                    "Ускорь движение кисти к моменту контакта.");

            if (!o.followThrough)
                return Feedback(TechniqueError.AttackNoFollowThrough,
                    "Нет продолжения движения после удара.",
                    "Проводи рукой вперёд и вниз после контакта.");

            return new TechniqueFeedback(TechniqueError.None, TechniqueError.None,
                "Техника атаки выглядит корректно.",
                "Сохрани timing, высоту контакта и продолжение движения.", true);
        }

        static TechniqueFeedback Feedback(TechniqueError error, string message, string correction)
        {
            return new TechniqueFeedback(error, TechniqueError.None, message, correction, true);
        }
    }
}