using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Rantau.Core
{
    /// <summary>Waktu game: hari ke-n + slot, dipetakan ke tanggal kalender akademik.</summary>
    public sealed class GameCalendar
    {
        readonly DateTime start;
        readonly GameState state;
        readonly List<CalendarEvent> events;

        public GameCalendar(string startDate, IEnumerable<CalendarEvent> events, GameState state)
        {
            start = Parse(startDate);
            this.state = state;
            this.events = events.OrderBy(e => Parse(e.start)).ToList();
        }

        public static DateTime Parse(string iso) =>
            DateTime.ParseExact(iso, "yyyy-MM-dd", CultureInfo.InvariantCulture);

        public DateTime Date => start.AddDays(state.day);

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
