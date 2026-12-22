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
            builder.Append(common == TechniqueError.None ? "не выявлена" : common.ToString());
            return builder.ToString();
        }
    }
}