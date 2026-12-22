using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Rantau.Core
{
    /// <summary>
    /// Waktu game: hari ke-n + 4 fase, dipetakan ke tanggal, semester, dan tahun ajaran.
    /// Waktu maju lewat aktivitas, bukan jam nyata, supaya pemain tidak kehilangan ujian karena jalan-jalan.
    /// </summary>
    public sealed class TimeSystem
    {
        readonly DateTime start;
        readonly GameState state;
        readonly List<CalendarEvent> events;

        public TimeSystem(string startDate, IEnumerable<CalendarEvent> events, GameState state)
        {
            start = Parse(startDate);
            this.state = state;
            this.events = events.OrderBy(e => Parse(e.start)).ToList();
        }

        public static DateTime Parse(string iso) =>
            DateTime.ParseExact(iso, "yyyy-MM-dd", CultureInfo.InvariantCulture);

        public DateTime Date => start.AddDays(state.day);

        /// <summary>Semester ganjil Juli-Desember, genap Januari-Juni.</summary>
        public bool IsOddSemester => Date.Month >= 7;

        public string AcademicYear
        {
            get { var y = IsOddSemester ? Date.Year : Date.Year - 1; return y + "/" + (y + 1); }
        }

        public int DaysUntil(CalendarEvent e) => (Parse(e.start) - Date).Days;

        public IEnumerable<CalendarEvent> Upcoming => events.Where(e => Parse(e.end) >= Date);

        public IEnumerable<CalendarEvent> ActiveEvents =>
            events.Where(e => Parse(e.start) <= Date && Date <= Parse(e.end));

        public bool IsActive(string eventId) => ActiveEvents.Any(e => e.id == eventId);

        public bool HasEnded(string eventId) => events.Any(e => e.id == eventId && Parse(e.end) < Date);

        public CalendarEvent NextEvent => events.FirstOrDefault(e => Parse(e.start) > Date);

        public void AdvanceSlot()
        {
            if (state.slot == TimeSlot.Malam) { state.slot = TimeSlot.Pagi; state.day++; }
            else state.slot++;
        }

        /// <summary>Lompat ke pagi hari pertama event berikutnya.</summary>
        public bool SkipToNextEvent()
        {
            var next = NextEvent;
            if (next == null) return false;
            state.day = (Parse(next.start) - start).Days;
            state.slot = TimeSlot.Pagi;
            return true;
        }
    }
}
