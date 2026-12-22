using System;
using System.Collections.Generic;
using System.Linq;

namespace Rantau.Education
{
    [Serializable]
    public class SnbtCombination
    {
        public int academic;
        public int vocational;
        public int minD3;
    }

    /// <summary>Aturan satu tahun seleksi. Berubah tiap tahun, karena itu hidup di JSON.</summary>
    [Serializable]
    public class SnpmbRules
    {
        public string year;
        public string note;
        public List<string> sources = new List<string>();
        public Dictionary<string, double> quotaPercent = new Dictionary<string, double>();
        public double eRaporBonusPercent;
        public bool snbpRequiresTka;
        public int snbpMaxChoices;
        public bool snbpTwoChoicesNeedHomeProvince;
        public int snbtMaxChoices;
        public int snbtFreeChoiceUpTo;
        public List<SnbtCombination> snbtCombinations = new List<SnbtCombination>();
        /// <summary>Keseimbangan game, bukan aturan resmi.</summary>
        public double gameTkaWeight;
    }

    [Serializable]
    public class School
    {
        public string id;
        public string name;
        public string province;
        /// <summary>A | B | C</summary>
        public string accreditation;
        public bool usesERapor;
        public int grade12Students;
        /// <summary>Sebaran nilai rapor teman seangkatan, untuk menghitung peringkat.</summary>
        public double peerMean;
        public double peerDeviation;
    }

    [Serializable]
    public class StudyProgram
    {
        public string id;
        public string name;
        /// <summary>S1 | D4 | D3</summary>
        public string level;
        public string campus;
        public string province;
        public double gameMinSnbp;
        public double gameMinUtbk;
    }

    public static class SnpmbRulesValidator
    {
        public static int EligibleQuota(SnpmbRules rules, School school)
        {
            var percent = rules.quotaPercent[school.accreditation] + (school.usesERapor ? rules.eRaporBonusPercent : 0);
            return (int)Math.Floor(school.grade12Students * percent / 100 + 1e-9);
        }

        /// <summary>Peringkat 1 = terbaik, dihitung dari sebaran normal nilai teman seangkatan.</summary>
        public static int Rank(School school, double raporAverage)
        {
            var z = (raporAverage - school.peerMean) / school.peerDeviation;
            return 1 + (int)Math.Round((school.grade12Students - 1) * (1 - NormalCdf(z)));
        }

        // Hampiran Zelen & Severo (Abramowitz-Stegun 26.2.17).
        static double NormalCdf(double z)
        {
            var t = 1 / (1 + 0.2316419 * Math.Abs(z));
            var tail = Math.Exp(-z * z / 2) / Math.Sqrt(2 * Math.PI) * t *
                (0.319381530 + t * (-0.356563782 + t * (1.781477937 + t * (-1.821255978 + t * 1.330274429))));
            return z >= 0 ? 1 - tail : tail;
        }

        public static bool IsEligible(SnpmbRules rules, School school, double raporAverage) =>
            Rank(school, raporAverage) <= EligibleQuota(rules, school);

        /// <returns>Kunci teks alasan penolakan (lihat strings.json); kosong berarti sah.</returns>
        public static List<string> CheckSnbp(SnpmbRules rules, School school, bool eligible, bool hasTka,
            IReadOnlyList<StudyProgram> choices)
        {
            var errors = new List<string>();
            if (!eligible) errors.Add("snpmb.err.notEligible");
            if (rules.snbpRequiresTka && !hasTka) errors.Add("snpmb.err.noTka");
            CheckCount(choices, rules.snbpMaxChoices, errors);
            if (rules.snbpTwoChoicesNeedHomeProvince && choices.Count >= 2 && choices.All(c => c.province != school.province))
                errors.Add("snpmb.err.homeProvince");
            return errors;
        }

        public static List<string> CheckSnbt(SnpmbRules rules, bool admittedBySnbp, IReadOnlyList<StudyProgram> choices)
        {
            var errors = new List<string>();
            if (admittedBySnbp) errors.Add("snpmb.err.alreadyAdmitted");
            CheckCount(choices, rules.snbtMaxChoices, errors);
            if (choices.Count > rules.snbtFreeChoiceUpTo && choices.Count <= rules.snbtMaxChoices)
            {
                var d3 = choices.Count(c => c.level == "D3");
                var academic = choices.Count(c => c.level == "S1");
                var vocational = choices.Count - academic;
                if (!rules.snbtCombinations.Any(k => k.academic == academic && k.vocational == vocational && d3 >= k.minD3))
                    errors.Add("snpmb.err.combination");
            }
            return errors;
        }

        static void CheckCount(IReadOnlyList<StudyProgram> choices, int max, List<string> errors)
        {
            if (choices.Count == 0) errors.Add("snpmb.err.noChoice");
            if (choices.Count > max) errors.Add("snpmb.err.tooMany");
            if (choices.Select(c => c.id).Distinct().Count() != choices.Count) errors.Add("snpmb.err.duplicate");
        }
    }
}
