using System;
using System.Collections.Generic;
using System.Linq;
using Rantau.Core;

namespace Rantau.Education
{
    public static class CurriculumExamEngine
    {
        /// <summary>Deterministik: jawaban yang sama selalu menghasilkan nilai yang sama. -1 = kosong.</summary>
        public static ExamAttempt Grade(ExamBank bank, IReadOnlyList<int> answers, int day)
        {
            if (answers.Count != bank.questions.Count)
                throw new ArgumentException("Jumlah jawaban tidak sama dengan jumlah soal.");
            var correct = bank.questions.Select((q, i) => q.AnswerIndex == answers[i]).ToArray();
            var count = correct.Count(c => c);
            return new ExamAttempt
            {
                bankId = bank.id,
                type = bank.type,
                correct = count,
                total = correct.Length,
                score = bank.type == "UTBK" ? IrtScore(bank.questions, correct)
                                            : Math.Round(100.0 * count / correct.Length, 2),
                day = day
            };
        }

        public static ScoreBand BandFor(ExamBank bank, double score) =>
            bank.bands.Where(b => score >= b.min).OrderByDescending(b => b.min).FirstOrDefault();

        /// <summary>
        /// Estimasi kemampuan EAP model 2PL dengan prior N(0,1), diskalakan 500 + 100*theta.
        /// Rumus resmi UTBK tidak dipublikasikan; ini pendekatan untuk game.
        /// </summary>
        public static double IrtScore(IReadOnlyList<ExamQuestion> items, IReadOnlyList<bool> correct)
        {
            double weighted = 0, total = 0;
            for (var step = -80; step <= 80; step++)
            {
                var theta = step * 0.05;
                var logL = -theta * theta / 2;
                for (var i = 0; i < items.Count; i++)
                {
                    var p = 1 / (1 + Math.Exp(-items[i].discrimination * (theta - items[i].difficulty)));
                    logL += Math.Log(correct[i] ? p : 1 - p);
                }
                var w = Math.Exp(logL);
                weighted += theta * w;
                total += w;
            }
            return Math.Round(Math.Max(200, Math.Min(1000, 500 + 100 * weighted / total)), 2);
        }

        /// <summary>
        /// Rata-rata berbobot ujian semester ini; null bila belum ada yang masuk rapor.
        /// Ujian yang jadwalnya sudah lewat tanpa dikerjakan dihitung 0.
        /// </summary>
        public static double? CurrentSemester(GameState state, IEnumerable<ExamBank> banks, Func<string, bool> eventEnded)
        {
            double sum = 0, weight = 0;
            foreach (var bank in banks.Where(b => b.raporWeight > 0))
            {
                var scores = state.exams.Where(e => e.bankId == bank.id).Select(e => e.score).ToList();
                if (scores.Count == 0 && (string.IsNullOrEmpty(bank.eventId) || !eventEnded(bank.eventId))) continue;
                sum += scores.DefaultIfEmpty(0).Max() * bank.raporWeight;
                weight += bank.raporWeight;
            }
            return weight > 0 ? sum / weight : (double?)null;
        }

        /// <summary>Rata-rata rapor semester 1-5 yang dipakai SNBP.</summary>
        public static double RaporAverage(PlayerProfile profile, GameState state, IEnumerable<ExamBank> banks,
            Func<string, bool> eventEnded)
        {
            var all = profile.priorSemesters.ToList();
            var current = CurrentSemester(state, banks, eventEnded);
            if (current.HasValue) all.Add(current.Value);
            return Math.Round(all.Average(), 2);
        }
    }
}
