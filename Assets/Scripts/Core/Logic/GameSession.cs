using System;
using System.Collections.Generic;
using System.Linq;
using Rantau.Education;
using Rantau.Relationship;
using Rantau.UI;

namespace Rantau.Core
{
    public sealed class ScreenOption
    {
        public string Label;
        public Action Pick;
        public string Color;
    }

    /// <summary>Isi panel yang sedang tampil. UI cukup menggambar ini; seluruh alur ada di GameSession.</summary>
    public sealed class ScreenContent
    {
        public string Title;
        public string Body;
        public string Expression;
        /// <summary>Tampilkan di bingkai HP, bukan panel cerita.</summary>
        public bool OnPhone;
        /// <summary>Layar utama HP: pilihan digambar sebagai ikon.</summary>
        public bool AppGrid;
        /// <summary>Terisi hanya di aplikasi Peta Kota.</summary>
        public CityData Map;
        public List<ScreenOption> Options = new List<ScreenOption>();
    }

    /// <summary>
    /// Otak permainan tanpa dependensi UnityEngine, sehingga satu playthrough utuh bisa diuji otomatis.
    /// </summary>
    public sealed class GameSession
    {
        public GameCatalog Catalog { get; }
        public GameState State { get; }
        public TimeSystem Calendar { get; }
        /// <summary>null = pemain bebas bergerak.</summary>
        public ScreenContent Screen { get; private set; }

        public CityData City => Catalog.Cities[State.cityId];
        public SmartphoneLogic Phone { get; }

        public event Action Changed;
        public event Action CityChanged;
        /// <summary>Dipanggil di titik aman untuk autosave.</summary>
        public event Action Checkpoint;

        public GameSession(GameCatalog catalog, GameState loaded = null)
        {
            Catalog = catalog;
            State = Prepare(loaded ?? new GameState { money = catalog.Profile.startMoney }, catalog);
            Calendar = new TimeSystem(catalog.Profile.startDate, catalog.Events, State);
            Phone = new SmartphoneLogic(this);
            Phone.ReceiveChats();
        }

        /// <summary>
        /// Melengkapi state baru, juga save versi lama atau yang merujuk data yang sudah dihapus.
        /// </summary>
        static GameState Prepare(GameState s, GameCatalog c)
        {
            var p = c.Profile;
            if (s.profile == null) s.profile = new McProfile { name = p.name, schoolId = p.schoolId, homeCity = p.homeCity };
            if (s.cityId == null || !c.Cities.ContainsKey(s.cityId)) s.cityId = s.profile.homeCity;
            if (s.vehicleId == null || !c.Vehicles.ContainsKey(s.vehicleId)) s.vehicleId = p.startVehicle;
            foreach (var kv in p.startStats) if (!s.stats.ContainsKey(kv.Key)) s.stats[kv.Key] = kv.Value;
            foreach (var kv in p.startAffinity) if (!s.affinity.ContainsKey(kv.Key)) s.affinity[kv.Key] = kv.Value;
            s.version = GameState.CurrentVersion;
            return s;
        }

        public double RaporAverage => CurriculumExamEngine.RaporAverage(Catalog.Profile, State, Catalog.Exams.Values, Calendar.HasEnded);
        public int Rank => SnpmbRulesValidator.Rank(Catalog.PlayerSchool, RaporAverage);
        public int Quota => SnpmbRulesValidator.EligibleQuota(Catalog.ActiveRules, Catalog.PlayerSchool);
        public bool IsEligible => Rank <= Quota;
        double? BestScore(string type) =>
            State.exams.Where(e => e.type == type).Select(e => (double?)e.score).Max();

        // ---------- Syarat dan efek ----------

        public bool Check(Condition c) =>
            c.flagsAll.All(State.flags.Contains) &&
            !c.flagsNone.Any(State.flags.Contains) &&
            (c.slots.Count == 0 || c.slots.Contains(State.slot)) &&
            (c.events.Count == 0 || c.events.Any(Calendar.IsActive)) &&
            c.minAffinity.All(kv => AffinitySystem.Get(State, kv.Key) >= kv.Value);

        public void Apply(Effects e)
        {
            foreach (var f in e.setFlags) State.flags.Add(f);
            foreach (var f in e.clearFlags) State.flags.Remove(f);
            foreach (var kv in e.affinity) AffinitySystem.Change(State, kv.Key, kv.Value);
            foreach (var kv in e.stats) State.stats[kv.Key] = Math.Max(0, Math.Min(100, State.stats[kv.Key] + kv.Value));
            if (e.money != 0) AddMoney(e.money, e.moneyLabel);
        }

        void AddMoney(long amount, string label)
        {
            State.money += amount;
            State.ledger.Add(new Transaction { day = State.day, label = label, amount = amount });
            if (State.ledger.Count > 50) State.ledger.RemoveAt(0);
        }

        public long TravelCost(CityData to) => to.id == State.profile.homeCity ? 0 : to.travelCost;

        public bool TravelTo(string cityId)
        {
            var to = Catalog.Cities[cityId];
            var cost = TravelCost(to);
            if (cityId == State.cityId || State.money < cost) return false;
            if (cost > 0) AddMoney(-cost, Catalog.Text("wallet.travel", to.name));
            State.cityId = cityId;
            Calendar.AdvanceSlot();
            Close();
            CityChanged?.Invoke();
            Commit();
            return true;
        }

        // ---------- Interaksi dunia ----------

        public List<Interaction> Available(WorldObject obj) => obj.interactions.Where(IsAvailable).ToList();

        bool IsAvailable(Interaction i)
        {
            if (!Check(i.when)) return false;
            switch (i.type)
            {
                case "exam": return Catalog.Exams[i.target].retakeAllowed || State.exams.All(e => e.bankId != i.target);
                case "snbp": return State.snbpChoices.Count == 0;
                case "snbt": return State.snbtChoices.Count == 0 && BestScore("UTBK") == null;
                case "skipToEvent": return Calendar.NextEvent != null;
                default: return true;
            }
        }

        public void Interact(WorldObject obj)
        {
            if (Screen != null) return;
            var list = Available(obj);
            if (list.Count == 0) { Message(obj.label, Catalog.Text("world.nothing")); return; }
            if (list.Count == 1) { Run(list[0]); return; }
            var menu = new ScreenContent { Title = obj.label, Body = Catalog.Text("world.choose") };
            foreach (var i in list) menu.Options.Add(Option(i.label, () => Run(i)));
            menu.Options.Add(Option(Catalog.Text("ui.close"), Close));
            Show(menu);
        }

        void Run(Interaction i)
        {
            Action done = () =>
            {
                if (i.advancesTime) Calendar.AdvanceSlot();
                Close();
                Commit();
            };
            switch (i.type)
            {
                case "dialogue":
                    ShowDialogue(new DialogueRunner(Catalog.Dialogues[i.target], Check, Apply), done);
                    break;
                case "exam": ShowQuestion(Catalog.Exams[i.target], new List<int>(), done); break;
                case "nextSlot": Calendar.AdvanceSlot(); done(); break;
                case "skipToEvent":
                    Calendar.SkipToNextEvent();
                    Message(Catalog.Text("calendar.title"),
                        Catalog.Text("calendar.now", string.Join(", ", Calendar.ActiveEvents.Select(e => e.label))), done);
                    break;
                case "snbp": ShowPicker(true, new List<StudyProgram>(), done); break;
                case "snbt": ShowPicker(false, new List<StudyProgram>(), done); break;
                case "results": ShowResults(done); break;
                default: throw new InvalidOperationException("Tipe interaksi tidak dikenal: " + i.type);
            }
        }

        // ---------- Dialog ----------

        void ShowDialogue(DialogueRunner run, Action done)
        {
            var node = run.Current;
            if (node == null) { done(); return; }
            var s = new ScreenContent
            {
                Title = node.speaker == "player" ? State.profile.name : Catalog.Npcs[node.speaker].name,
                Body = node.text.Replace("{nama}", State.profile.name),
                Expression = node.expression
            };
            foreach (var c in run.Choices)
                s.Options.Add(Option(c.text, () => { run.Choose(c); ShowDialogue(run, done); }));
            if (s.Options.Count == 0)
                s.Options.Add(Option(Catalog.Text("ui.next"), () => { run.Continue(); ShowDialogue(run, done); }));
            Show(s);
        }

        // ---------- Ujian ----------

        void ShowQuestion(ExamBank bank, List<int> answers, Action done)
        {
            if (answers.Count == bank.questions.Count) { FinishExam(bank, answers, done); return; }
            var q = bank.questions[answers.Count];
            var s = new ScreenContent
            {
                Title = Catalog.Text("exam.header", bank.title, answers.Count + 1, bank.questions.Count),
                Body = q.stem
            };
            for (var k = 0; k < q.options.Count; k++)
            {
                var index = k;
                s.Options.Add(Option($"{(char)('A' + k)}. {q.options[k].text}",
                    () => { answers.Add(index); ShowQuestion(bank, answers, done); }));
            }
            Show(s);
        }

        void FinishExam(ExamBank bank, List<int> answers, Action done)
        {
            var attempt = CurriculumExamEngine.Grade(bank, answers, State.day);
            // Remedial formatif hanya menambah nilai; dampak cerita berlaku sekali, pada percobaan pertama.
            var first = State.exams.All(e => e.bankId != bank.id);
            State.exams.Add(attempt);
            var band = CurriculumExamEngine.BandFor(bank, attempt.score);
            if (first && band != null) Apply(band.effects);
            var body = Catalog.Text("exam.result", attempt.correct, attempt.total, attempt.score.ToString("0.##"));
            if (band != null) body += "\n\n" + band.message;
            if (bank.raporWeight > 0) body += "\n\n" + Catalog.Text("exam.rapor", RaporAverage.ToString("0.00"), Rank, Quota);
            var s = new ScreenContent { Title = bank.title, Body = body };
            s.Options.Add(Option(Catalog.Text("exam.review"), () => ShowReview(bank, answers, 0, done)));
            s.Options.Add(Option(Catalog.Text("ui.done"), done));
            Show(s);
        }

        void ShowReview(ExamBank bank, List<int> answers, int n, Action done)
        {
            if (n == bank.questions.Count) { done(); return; }
            var q = bank.questions[n];
            var picked = q.options[answers[n]];
            var note = answers[n] == q.AnswerIndex ? "" : Catalog.Text("exam.yourAnswer", picked.text, picked.misconception) + "\n\n";
            Message(Catalog.Text("exam.header", bank.title, n + 1, bank.questions.Count),
                q.stem + "\n\n" + note + Catalog.Text("exam.key", q.answer, q.options[q.AnswerIndex].text, q.explanation),
                () => ShowReview(bank, answers, n + 1, done));
        }

        // ---------- Portal SNPMB ----------

        void ShowPicker(bool snbp, List<StudyProgram> chosen, Action done)
        {
            var rules = Catalog.ActiveRules;
            var max = snbp ? rules.snbpMaxChoices : rules.snbtMaxChoices;
            var s = new ScreenContent
            {
                Title = Catalog.Text(snbp ? "snpmb.titleSnbp" : "snpmb.titleSnbt"),
                Body = (snbp ? Catalog.Text(IsEligible ? "snpmb.eligible" : "snpmb.notEligible", Rank, Quota) + "\n" : "") +
                       Catalog.Text("snpmb.chosen", chosen.Count, max,
                           chosen.Count == 0 ? "-" : string.Join("\n", chosen.Select((p, i) => $"{i + 1}. {Label(p)}")))
            };
            if (chosen.Count > 0) s.Options.Add(Option(Catalog.Text("snpmb.submit"), () => Submit(snbp, chosen, done)));
            if (chosen.Count < max)
                foreach (var p in Catalog.Programs.Values.Where(p => !chosen.Contains(p)))
                    s.Options.Add(Option("+ " + Label(p), () => ShowPicker(snbp, chosen.Append(p).ToList(), done)));
            if (chosen.Count > 0) s.Options.Add(Option(Catalog.Text("snpmb.reset"), () => ShowPicker(snbp, new List<StudyProgram>(), done)));
            s.Options.Add(Option(Catalog.Text("ui.close"), Close));
            Show(s);
        }

        static string Label(StudyProgram p) => $"{p.level} {p.name}, {p.campus}";

        void Submit(bool snbp, List<StudyProgram> chosen, Action done)
        {
            var rules = Catalog.ActiveRules;
            var errors = snbp
                ? SnpmbRulesValidator.CheckSnbp(rules, Catalog.PlayerSchool, IsEligible, BestScore("TKA") != null, chosen)
                : SnpmbRulesValidator.CheckSnbt(rules, State.admittedVia == "SNBP", chosen);
            var title = Catalog.Text(snbp ? "snpmb.titleSnbp" : "snpmb.titleSnbt");
            if (errors.Count > 0)
            {
                Message(title, Catalog.Text("snpmb.rejected", string.Join("\n", errors.Select(e => "- " + Catalog.Text(e)))),
                    () => ShowPicker(snbp, chosen, done));
                return;
            }
            (snbp ? State.snbpChoices : State.snbtChoices).AddRange(chosen.Select(p => p.id));
            State.flags.Add(snbp ? "daftar_snbp" : "daftar_snbt");
            Message(title, Catalog.Text("snpmb.accepted"), done);
        }

        void ShowResults(Action done)
        {
            var title = Catalog.Text("snpmb.titleResults");
            if (Calendar.IsActive("pengumuman_snbp") && State.snbpChoices.Count > 0 && !State.flags.Contains("snbp_diumumkan"))
            {
                State.flags.Add("snbp_diumumkan");
                var w = Catalog.ActiveRules.gameTkaWeight;
                var score = RaporAverage * (1 - w) + (BestScore("TKA") ?? 0) * w;
                Announce("SNBP", State.snbpChoices, p => score >= p.gameMinSnbp, title, done);
            }
            else if (Calendar.IsActive("pengumuman_snbt") && State.snbtChoices.Count > 0 && BestScore("UTBK") != null &&
                     !State.flags.Contains("snbt_diumumkan"))
            {
                State.flags.Add("snbt_diumumkan");
                var score = BestScore("UTBK").Value;
                Announce("SNBT", State.snbtChoices, p => score >= p.gameMinUtbk, title, done);
            }
            else Message(title, State.admittedProgramId == null
                ? Catalog.Text("snpmb.noResult")
                : Catalog.Text("snpmb.pass", State.admittedVia, Label(Catalog.Programs[State.admittedProgramId])), done);
        }

        void Announce(string via, List<string> choices, Func<StudyProgram, bool> passes, string title, Action done)
        {
            // Urutan pilihan = prioritas.
            var hit = choices.Select(id => Catalog.Programs[id]).FirstOrDefault(passes);
            State.flags.Add((hit != null ? "lolos_" : "gagal_") + via.ToLowerInvariant());
            if (hit != null) { State.admittedProgramId = hit.id; State.admittedVia = via; }
            State.educationStage = hit != null ? "LOLOS_PTN" : via == "SNBT" ? "GAGAL_SELEKSI" : State.educationStage;
            Message(title, hit != null ? Catalog.Text("snpmb.pass", via, Label(hit)) : Catalog.Text("snpmb.fail", via), done);
        }

        // ---------- Layar ----------

        internal static ScreenOption Option(string label, Action pick) => new ScreenOption { Label = label, Pick = pick };

        void Message(string title, string body, Action next = null)
        {
            var s = new ScreenContent { Title = title, Body = body };
            s.Options.Add(Option(Catalog.Text("ui.next"), next ?? Close));
            Show(s);
        }

        internal void Commit() => Checkpoint?.Invoke();
        internal void Show(ScreenContent s) { Screen = s; Changed?.Invoke(); }
        internal void Close() { Screen = null; Phone.ReceiveChats(); Changed?.Invoke(); }
    }
}
