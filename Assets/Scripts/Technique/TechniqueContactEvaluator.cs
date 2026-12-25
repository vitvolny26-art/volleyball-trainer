using UnityEngine;

namespace VolleyballTrainer.Technique
{
    /// <summary>Converts a contact event into feedback without changing ball state or lesson state.</summary>
    public static class TechniqueContactEvaluator
    {
        public static TechniqueEvaluation EvaluateForearmPass(TechniqueContactEvent contact)
        {
            if (!contact.contactDetected)
            {
                return new TechniqueEvaluation(
                    contact,
                    TechniqueFeedback.NotEvaluable("Контакт не был уверенно обнаружен."));
            }

            var platformAngle = Mathf.Abs(Vector3.Angle(
                contact.handNormal.sqrMagnitude > 0.0001f ? contact.handNormal : Vector3.up,
                Vector3.up));

            var handSeparation = 0f;
            var armSwingSpeed = contact.handVelocity.magnitude;

            var observation = new ForearmPassTechniqueAnalyzer.Observation(
                contactHeight: contact.contactHeight,
                platformAngleDegrees: platformAngle,
                contactTimingErrorSeconds: contact.timingErrorSeconds,
                squatDepth: contact.squatDepth,
                handSeparationMeters: handSeparation,
                contactOnForearms: contact.contactOnForearms,
                armSwingSpeed: armSwingSpeed,
                handConfidence: contact.confidence,
                bodyConfidence: contact.confidence);

            return new TechniqueEvaluation(
                contact,
                ForearmPassTechniqueAnalyzer.Analyze(observation));
        }

        public static TechniqueEvaluation EvaluateAttack(TechniqueContactEvent contact)
        {
            if (!contact.contactDetected)
                return new TechniqueEvaluation(
                    contact,
                    TechniqueFeedback.NotEvaluable("Атакующий контакт не был уверенно обнаружен."));

            var observation = new AttackTechniqueAnalyzer.Observation(
                contactHeight: contact.contactHeight,
                timingErrorSeconds: contact.timingErrorSeconds,
                swingSpeed: contact.handVelocity.magnitude,
                elbowHeight: contact.handPosition.y,
                wristLeadMeters: Mathf.Max(0f, contact.handPosition.z - contact.ballPosition.z),
                followThrough: contact.handVelocity.magnitude > 0.15f,
                handConfidence: contact.confidence,
                bodyConfidence: contact.confidence);

            return new TechniqueEvaluation(
                contact,
                AttackTechniqueAnalyzer.Analyze(observation));
        }

        public static TechniqueEvaluation EvaluateOverheadSet(TechniqueContactEvent contact)
        {
            if (!contact.contactDetected)
                return new TechniqueEvaluation(contact,
                    TechniqueFeedback.NotEvaluable("Контакт верхней передачи не был обнаружен."));

            var observation = new OverheadSetTechniqueAnalyzer.Observation(
                contactHeight: contact.contactHeight,
                timingErrorSeconds: contact.timingErrorSeconds,
                handSeparationMeters: .20f,
                symmetryErrorMeters: 0f,
                wristSpeed: contact.handVelocity.magnitude,
                fingertipContact: true,
                handConfidence: contact.confidence,
                bodyConfidence: contact.confidence);

            return new TechniqueEvaluation(
                contact,
                OverheadSetTechniqueAnalyzer.Analyze(observation));
        }
    }
}