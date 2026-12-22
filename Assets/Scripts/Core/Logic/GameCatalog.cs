using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Rantau.Education;
using Rantau.Relationship;

namespace Rantau.Core
{
    [Serializable]
    public class GameManifest
    {
        public string city;
        public List<string> exams = new List<string>();
        public List<string> dialogues = new List<string>();
    }

    /// <summary>Semua konten dari Assets/GameData. Field JSON yang salah ketik langsung gagal dimuat.</summary>
    public sealed class GameCatalog
    {
        static readonly JsonSerializerSettings Strict =
            new JsonSerializerSettings { MissingMemberHandling = MissingMemberHandling.Error };

        public PlayerProfile Profile { get; private set; }
        public CityData City { get; private set; }
        public List<CalendarEvent> Events { get; private set; }
        public Dictionary<string, NpcProfile> Npcs { get; private set; }
        public Dictionary<string, School> Schools { get; private set; }
        public Dictionary<string, StudyProgram> Programs { get; private set; }
        public Dictionary<string, SnpmbRules> Rules { get; private set; }
        public Dictionary<string, ExamBank> Exams { get; private set; }
        public Dictionary<string, DialogueTree> Dialogues { get; private set; }
        Dictionary<string, string> strings;

        public School PlayerSchool => Schools[Profile.schoolId];
        public SnpmbRules ActiveRules => Rules[Profile.examYear];

        /// <param name="read">Menerima path tanpa ekstensi, mis. "exams/tka_matematika".</param>
        public static GameCatalog Load(Func<string, string> read)
        {
            T Get<T>(string path)
            {
                try { return JsonConvert.DeserializeObject<T>(read(path), Strict); }
                catch (JsonException e) { throw new InvalidDataException($"GameData/{path}.json: {e.Message}", e); }
            }

            var manifest = Get<GameManifest>("manifest");
            return new GameCatalog
            {
                Profile = Get<PlayerProfile>("player"),
                City = Get<CityData>(manifest.city),
                Events = Get<List<CalendarEvent>>("calendar"),
                Npcs = Get<List<NpcProfile>>("npcs").ToDictionary(x => x.id),
                Schools = Get<List<School>>("schools").ToDictionary(x => x.id),
                Programs = Get<List<StudyProgram>>("programs").ToDictionary(x => x.id),
                Rules = Get<List<SnpmbRules>>("snpmb_rules").ToDictionary(x => x.year),
                strings = Get<Dictionary<string, string>>("strings"),
                Exams = manifest.exams.Select(p => Get<ExamBank>("exams/" + p)).ToDictionary(x => x.id),
                Dialogues = manifest.dialogues.Select(p => Get<DialogueTree>("dialogues/" + p)).ToDictionary(x => x.id)
            };
        }

        public bool HasText(string key) => strings.ContainsKey(key);

        public string Text(string key, params object[] args) =>
            strings.TryGetValue(key, out var s) ? string.Format(s, args) : "#" + key;

        public List<string> Validate()
        {
            var errors = new List<string>();
            foreach (var bank in Exams.Values) errors.AddRange(ExamBankValidator.Validate(bank));
            foreach (var tree in Dialogues.Values) errors.AddRange(DialogueRunner.Validate(tree, new HashSet<string>(Npcs.Keys)));

            var eventIds = new HashSet<string>(Events.Select(e => e.id));
            foreach (var b in Exams.Values.Where(b => !string.IsNullOrEmpty(b.eventId) && !eventIds.Contains(b.eventId)))
                errors.Add($"exams/{b.id}: event '{b.eventId}' tidak ada");
            foreach (var e in Events.Where(e => GameCalendar.Parse(e.start) > GameCalendar.Parse(e.end)))
                errors.Add($"calendar/{e.id}: tanggal selesai sebelum mulai");
            foreach (var s in Schools.Values.Where(s => Rules.Values.Any(r => !r.quotaPercent.ContainsKey(s.accreditation))))
                errors.Add($"schools/{s.id}: akreditasi '{s.accreditation}' tidak ada di aturan kuota");
            foreach (var p in Programs.Values.Where(p => p.level != "S1" && p.level != "D4" && p.level != "D3"))
                errors.Add($"programs/{p.id}: jenjang '{p.level}' tidak dikenal");
            if (!Schools.ContainsKey(Profile.schoolId)) errors.Add("player: schoolId tidak ada");
            if (!Rules.ContainsKey(Profile.examYear)) errors.Add("player: examYear tidak ada di snpmb_rules");

            var types = new HashSet<string> { "dialogue", "exam", "nextSlot", "skipToEvent", "snbp", "snbt", "results" };
            foreach (var o in City.objects)
            {
                if (!string.IsNullOrEmpty(o.npcId) && !Npcs.ContainsKey(o.npcId)) errors.Add($"{City.id}/{o.id}: npcId tidak ada");
                foreach (var i in o.interactions)
                {
                    var at = $"{City.id}/{o.id}/{i.id}";
                    if (!types.Contains(i.type)) errors.Add($"{at}: tipe '{i.type}' tidak dikenal");
                    if (i.type == "dialogue" && !Dialogues.ContainsKey(i.target ?? "")) errors.Add($"{at}: dialog '{i.target}' tidak ada");
                    if (i.type == "exam" && !Exams.ContainsKey(i.target ?? "")) errors.Add($"{at}: ujian '{i.target}' tidak ada");
                    foreach (var e in i.when.events.Where(e => !eventIds.Contains(e))) errors.Add($"{at}: event '{e}' tidak ada");
                }
            }
            return errors;
        }
    }
}
