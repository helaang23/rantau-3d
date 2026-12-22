using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Rantau.Education
{
    /// <summary>
    /// Penjaga aturan anti-tebak-pola. Yang bisa diukur diperiksa di sini; benar-tidaknya kunci dan
    /// masuk-akalnya pengecoh tetap harus ditinjau manusia.
    /// </summary>
    public static class ExamBankValidator
    {
        public const double MaxLengthRatio = 1.2;

        static readonly Regex Negation = new Regex(@"\b(tidak|bukan|tanpa|belum|jangan|kecuali)\b", RegexOptions.IgnoreCase);
        static readonly Regex Absolute = new Regex(@"\b(selalu|pasti|semua|seluruh|hanya|mutlak)\b", RegexOptions.IgnoreCase);

        static readonly (string name, Func<string, bool> test)[] Features =
        {
            ("kata negasi", t => Negation.IsMatch(t)),
            ("kata mutlak", t => Absolute.IsMatch(t)),
            ("angka", t => t.Any(char.IsDigit)),
            ("tanda kurung", t => t.Contains("(")),
            ("koma", t => t.Contains(",")),
            ("titik di akhir", t => t.EndsWith(".")),
            ("huruf kapital di awal", t => char.IsUpper(t[0]))
        };

        public static List<string> Validate(ExamBank bank)
        {
            var errors = new List<string>();
            var expected = bank.level == "SD" ? 4 : 5;
            if (bank.questions.Count == 0) { errors.Add($"{bank.id}: bank kosong"); return errors; }
            if (bank.questions.Select(q => q.id).Distinct().Count() != bank.questions.Count)
                errors.Add($"{bank.id}: id soal ganda");
            if (!bank.bands.Any(b => b.min <= 0)) errors.Add($"{bank.id}: tidak ada band nilai untuk skor terendah");

            foreach (var q in bank.questions) ValidateQuestion(bank.id, q, expected, errors);
            if (errors.Count == 0) ValidateKeys(bank, expected, errors);
            return errors;
        }

        static void ValidateQuestion(string bankId, ExamQuestion q, int expected, List<string> errors)
        {
            var at = $"{bankId}/{q.id}";
            if (q.options.Count != expected) { errors.Add($"{at}: harus {expected} opsi, ada {q.options.Count}"); return; }
            if (q.options.Any(o => string.IsNullOrWhiteSpace(o.text))) { errors.Add($"{at}: ada opsi kosong"); return; }
            if (q.answer == null || q.answer.Length != 1 || q.AnswerIndex < 0 || q.AnswerIndex >= expected)
            { errors.Add($"{at}: kunci '{q.answer}' tidak valid"); return; }
            if (string.IsNullOrWhiteSpace(q.stem) || string.IsNullOrWhiteSpace(q.explanation))
                errors.Add($"{at}: soal atau pembahasan kosong");

            var texts = q.options.Select(o => o.text.Trim()).ToList();
            if (texts.Distinct(StringComparer.OrdinalIgnoreCase).Count() != expected) errors.Add($"{at}: opsi ganda");

            int min = texts.Min(t => t.Length), max = texts.Max(t => t.Length);
            if (max > min * MaxLengthRatio + 1e-9)
                errors.Add($"{at}: panjang opsi {min}-{max} karakter melebihi selisih 20%");

            for (var i = 0; i < expected; i++)
            {
                var hasNote = !string.IsNullOrWhiteSpace(q.options[i].misconception);
                if (i != q.AnswerIndex && !hasNote) errors.Add($"{at}: pengecoh {(char)('A' + i)} tanpa miskonsepsi");
                if (i == q.AnswerIndex && hasNote) errors.Add($"{at}: kunci tidak boleh punya miskonsepsi");
            }

            // Ciri yang hanya dimiliki (atau hanya tidak dimiliki) satu opsi membuatnya menonjol.
            foreach (var (name, test) in Features)
            {
                var n = texts.Count(test);
                if (n == 1 || n == expected - 1) errors.Add($"{at}: hanya satu opsi yang berbeda soal {name}");
            }
        }

        static void ValidateKeys(ExamBank bank, int optionCount, List<string> errors)
        {
            var n = bank.questions.Count;
            var cap = (n + optionCount - 1) / optionCount;
            foreach (var g in bank.questions.GroupBy(q => q.answer).Where(g => g.Count() > cap))
                errors.Add($"{bank.id}: kunci {g.Key} muncul {g.Count()}x dari {n} soal (maksimal {cap})");

            // Bila kunci terlalu sering jadi opsi terpanjang/terpendek, siswa bisa menebak dari panjangnya.
            if (n < 4) return;
            foreach (var longest in new[] { true, false })
            {
                var hits = bank.questions.Count(q =>
                {
                    var key = q.options[q.AnswerIndex].text.Length;
                    return q.options.Where((o, i) => i != q.AnswerIndex)
                                    .All(o => longest ? o.text.Length < key : o.text.Length > key);
                });
                if (hits > n / 2) errors.Add($"{bank.id}: kunci menjadi opsi {(longest ? "terpanjang" : "terpendek")} pada {hits}/{n} soal");
            }
        }
    }
}
