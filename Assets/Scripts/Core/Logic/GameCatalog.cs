using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Rantau.Education;
using Rantau.Player;
using Rantau.Relationship;
using Rantau.UI;
using Rantau.World;

namespace Rantau.Core
{
    [Serializable]
    public class GameManifest
    {
        public List<string> cities = new List<string>();
        public List<string> exams = new List<string>();
        public List<string> dialogues = new List<string>();
    }

    /// <summary>Semua konten dari Assets/GameData. Field JSON yang salah ketik langsung gagal dimuat.</summary>
    public sealed class GameCatalog
    {
        static readonly JsonSerializerSettings Strict =
            new JsonSerializerSettings { MissingMemberHandling = MissingMemberHandling.Error };

        public PlayerProfile Profile { get; private set; }
        public Dictionary<string, CityData> Cities { get; private set; }
        public Dictionary<string, VehicleSpec> Vehicles { get; private set; }
        public List<ChatThread> Chats { get; private set; }
        public LightingData Lighting { get; private set; }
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
                Cities = manifest.cities.Select(p => Get<CityData>("cities/" + p)).ToDictionary(x => x.id),
                Vehicles = Get<List<VehicleSpec>>("vehicles").ToDictionary(x => x.id),
                Chats = Get<List<ChatThread>>("chats"),
                Lighting = Get<LightingData>("lighting"),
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
            foreach (var e in Events.Where(e => TimeSystem.Parse(e.start) > TimeSystem.Parse(e.end)))
                errors.Add($"calendar/{e.id}: tanggal selesai sebelum mulai");
            foreach (var s in Schools.Values.Where(s => Rules.Values.Any(r => !r.quotaPercent.ContainsKey(s.accreditation))))
                errors.Add($"schools/{s.id}: akreditasi '{s.accreditation}' tidak ada di aturan kuota");
            foreach (var p in Programs.Values.Where(p => p.level != "S1" && p.level != "D4" && p.level != "D3"))
                errors.Add($"programs/{p.id}: jenjang '{p.level}' tidak dikenal");
            if (!Schools.ContainsKey(Profile.schoolId)) errors.Add("player: schoolId tidak ada");
            if (!Rules.ContainsKey(Profile.examYear)) errors.Add("player: examYear tidak ada di snpmb_rules");

            if (!Cities.ContainsKey(Profile.homeCity ?? "")) errors.Add("player: homeCity tidak ada");
            if (!Vehicles.ContainsKey(Profile.startVehicle ?? "")) errors.Add("player: startVehicle tidak ada");
            foreach (var s in Stats.All.Where(s => !Profile.startStats.ContainsKey(s))) errors.Add($"player: statistik {s} belum diisi");
            errors.AddRange(Lighting.Validate(Cities.Keys));
            if (Chats.Select(c => c.id).Distinct().Count() != Chats.Count) errors.Add("chats: id ganda");
            foreach (var c in Chats)
            {
                if (!Npcs.ContainsKey(c.npcId ?? "")) errors.Add($"chats/{c.id}: npcId tidak ada");
                if (c.messages.Count == 0) errors.Add($"chats/{c.id}: tidak ada pesan");
                foreach (var e in c.when.events.Where(e => !eventIds.Contains(e))) errors.Add($"chats/{c.id}: event '{e}' tidak ada");
            }
            foreach (var (at, e) in AllEffects())
            {
                foreach (var s in e.stats.Keys.Where(s => !Stats.All.Contains(s))) errors.Add($"{at}: statistik '{s}' tidak dikenal");
                foreach (var n in e.affinity.Keys.Where(n => !Npcs.ContainsKey(n))) errors.Add($"{at}: NPC '{n}' tidak ada");
                if (e.money != 0 && string.IsNullOrEmpty(e.moneyLabel)) errors.Add($"{at}: moneyLabel kosong");
            }
            foreach (var city in Cities.Values) ValidateCity(city, eventIds, errors);
            return errors;
        }

        IEnumerable<(string at, Effects effects)> AllEffects() =>
            Exams.Values.SelectMany(b => b.bands.Select(x => ("exams/" + b.id, x.effects)))
                .Concat(Dialogues.Values.SelectMany(d => d.nodes.SelectMany(n =>
                    n.choices.Select(c => c.effects).Append(n.effects).Select(e => ("dialogues/" + d.id + "/" + n.id, e)))))
                .Concat(Chats.SelectMany(c => c.replies.Select(r => ("chats/" + c.id, r.effects))));

        void ValidateCity(CityData city, HashSet<string> eventIds, List<string> errors)
        {
            if (city.objects.All(o => o.kind != "ground")) errors.Add($"{city.id}: tidak ada objek ground");
            var types = new HashSet<string> { "dialogue", "exam", "nextSlot", "skipToEvent", "snbp", "snbt", "results" };
            foreach (var o in city.objects)
            {
                if (!string.IsNullOrEmpty(o.npcId) && !Npcs.ContainsKey(o.npcId)) errors.Add($"{city.id}/{o.id}: npcId tidak ada");
                foreach (var i in o.interactions)
                {
                    var at = $"{city.id}/{o.id}/{i.id}";
                    if (!types.Contains(i.type)) errors.Add($"{at}: tipe '{i.type}' tidak dikenal");
                    if (i.type == "dialogue" && !Dialogues.ContainsKey(i.target ?? "")) errors.Add($"{at}: dialog '{i.target}' tidak ada");
                    if (i.type == "exam" && !Exams.ContainsKey(i.target ?? "")) errors.Add($"{at}: ujian '{i.target}' tidak ada");
                    foreach (var e in i.when.events.Where(e => !eventIds.Contains(e))) errors.Add($"{at}: event '{e}' tidak ada");
                }
            }
        }
    }
}
