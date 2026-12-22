using System;
using System.Collections.Generic;
using Rantau.Core;

namespace Rantau.Education
{
    [Serializable]
    public class ExamOption
    {
        public string text;
        /// <summary>Miskonsepsi yang melandasi pengecoh. Wajib untuk opsi salah.</summary>
        public string misconception;
    }

    [Serializable]
    public class ExamQuestion
    {
        public string id;
        public string stem;
        public List<ExamOption> options = new List<ExamOption>();
        /// <summary>Huruf kunci: A-E.</summary>
        public string answer;
        public string explanation;
        /// <summary>Parameter IRT 2PL, hanya dipakai bank UTBK.</summary>
        public double discrimination = 1;
        public double difficulty;

        public int AnswerIndex => string.IsNullOrEmpty(answer) ? -1 : answer[0] - 'A';
    }

    [Serializable]
    public class ScoreBand
    {
        public double min;
        public string message;
        public Effects effects = new Effects();
    }

    [Serializable]
    public class ExamBank
    {
        public string id;
        public string title;
        /// <summary>FORMATIF | ASTS | ASAS | TKA | UTBK</summary>
        public string type;
        /// <summary>SD | SMP | SMA</summary>
        public string level;
        public string subject;
        public bool retakeAllowed;
        /// <summary>Event kalender ujian ini. Bila lewat tanpa dikerjakan, nilainya 0 di rapor.</summary>
        public string eventId;
        /// <summary>Bobot terhadap nilai rapor semester berjalan; 0 = tidak masuk rapor.</summary>
        public double raporWeight;
        public List<ExamQuestion> questions = new List<ExamQuestion>();
        /// <summary>Diurutkan bebas; band dengan min tertinggi yang tercapai yang berlaku.</summary>
        public List<ScoreBand> bands = new List<ScoreBand>();
    }
}
