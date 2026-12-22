namespace VolleyballTrainer.Technique
{
    public enum TechniqueError
    {
        None,
        TrackingLowConfidence,
        HandsSeparated,
        ContactTooHigh,
        ContactTooLow,
        PlatformTooVertical,
        ContactTooLate,
        ContactTooEarly,
        InsufficientSquat,
        ContactOutsideForearms,
        ExcessiveArmSwing,
        SetHandsTooLow,
        SetHandsTooSeparated,
        SetHandsAsymmetric,
        SetContactOnPalms,
        AttackContactTooLow,
        AttackElbowTooLow,
        AttackWristBehind,
        AttackSwingTooSlow,
        AttackNoFollowThrough
    }

    public readonly struct TechniqueFeedback
    {
        public readonly TechniqueError PrimaryError;
        public readonly TechniqueError SecondaryError;
        public readonly string Message;
        public readonly string Correction;
        public readonly bool IsEvaluable;

        public TechniqueFeedback(
            TechniqueError primaryError,
            TechniqueError secondaryError,
            string message,
            string correction,
            bool isEvaluable)
        {
            PrimaryError = primaryError;
            SecondaryError = secondaryError;
            Message = message;
            Correction = correction;
            IsEvaluable = isEvaluable;
        }

        public static TechniqueFeedback NotEvaluable(string message)
        {
            return new TechniqueFeedback(
                TechniqueError.TrackingLowConfidence,
                TechniqueError.None,
                message,
                "Повтори движение так, чтобы обе руки оставались в поле камеры.",
                false);
        }
    }
}