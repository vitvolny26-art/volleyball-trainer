using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace VolleyballTrainer.Technique
{
    public sealed class TechniqueSessionStats
    {
        readonly List<TechniqueEvaluation> evaluations = new List<TechniqueEvaluation>();

        public int Count => evaluations.Count;
        public int CorrectCount
        {
            get
            {
                int count = 0;
                foreach (var item in evaluations)
                    if (item.Feedback.IsEvaluable &&
                        item.Feedback.PrimaryError == TechniqueError.None)
                        count++;
                return count;
            }
        }

        public void Reset() => evaluations.Clear();

        public void Record(TechniqueEvaluation evaluation)
        {
            evaluations.Add(evaluation);
        }

        public TechniqueError MostCommonError()
        {
            var counts = new Dictionary<TechniqueError, int>();
            foreach (var item in evaluations)
            {
                var error = item.Feedback.PrimaryError;
                if (error == TechniqueError.None ||
                    error == TechniqueError.TrackingLowConfidence)
                    continue;

                counts[error] = counts.TryGetValue(error, out var value) ? value + 1 : 1;
            }

            TechniqueError result = TechniqueError.None;
            int max = 0;
            foreach (var pair in counts)
            {
                if (pair.Value > max)
                {
                    result = pair.Key;
                    max = pair.Value;
                }
            }

            return result;
        }

        public static string ErrorDisplayName(TechniqueError error)
        {
            switch(error)
            {
                case TechniqueError.HandsSeparated: return "Руки разошлись в момент контакта";
                case TechniqueError.ContactTooHigh: return "Точка контакта слишком высокая";
                case TechniqueError.ContactTooLow: return "Точка контакта слишком низкая";
                case TechniqueError.PlatformTooVertical: return "Платформа слишком вертикальная";
                case TechniqueError.ContactTooLate: return "Контакт выполнен поздно";
                case TechniqueError.ContactTooEarly: return "Замах начался слишком рано";
                case TechniqueError.InsufficientSquat: return "Недостаточный присед";
                case TechniqueError.ContactOutsideForearms: return "Контакт выполнен не предплечьями";
                case TechniqueError.ExcessiveArmSwing: return "Слишком сильный мах руками";
                case TechniqueError.SetHandsTooLow: return "Руки слишком низко для верхней передачи";
                case TechniqueError.SetHandsTooSeparated: return "Окно передачи слишком широкое";
                case TechniqueError.SetHandsAsymmetric: return "Руки сработали несимметрично";
                case TechniqueError.SetContactOnPalms: return "Контакт выполнен ладонями";
                case TechniqueError.AttackContactTooLow: return "Точка атаки слишком низкая";
                case TechniqueError.AttackElbowTooLow: return "Локоть слишком низко";
                case TechniqueError.AttackWristBehind: return "Кисть отстаёт от точки удара";
                case TechniqueError.AttackSwingTooSlow: return "Недостаточная скорость замаха";
                case TechniqueError.AttackNoFollowThrough: return "Нет продолжения движения после удара";
                case TechniqueError.TrackingLowConfidence: return "Камера плохо видела движение";
                default: return "Не выявлена";
            }
        }

        public string BuildSummary()
        {
            if (evaluations.Count == 0)
                return "Техника: нет данных.";

            float timing = 0f;
            float height = 0f;
            float speed = 0f;
            float squat = 0f;
            foreach (var item in evaluations)
            {
                var contact = item.Contact;
                timing += contact.timingErrorSeconds;
                height += contact.contactHeight;
                speed += contact.handVelocity.magnitude;
                squat += contact.squatDepth;
            }

            var common = MostCommonError();
            var builder = new StringBuilder();
            builder.AppendLine($"Приёмы: {CorrectCount}/{evaluations.Count} корректно");
            builder.AppendLine($"Средний timing: {timing / evaluations.Count:+0.000;-0.000;0.000} с");
            builder.AppendLine($"Средняя высота: {height / evaluations.Count:0.00} м");
            builder.AppendLine($"Средняя скорость руки: {speed / evaluations.Count:0.00} м/с");
            builder.AppendLine($"Средний присед: {squat / evaluations.Count:0.00} м");
            builder.Append("Главная ошибка: ");
            builder.Append(ErrorDisplayName(common));
            return builder.ToString();
        }
    }
}