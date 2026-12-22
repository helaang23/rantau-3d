using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Rantau.Core;
using Rantau.Education;
using Xunit;

public class LogicTests
{
    static string Root([CallerFilePath] string me = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(me), "../.."));
    static string DataDir => Path.Combine(Root(), "Assets/GameData/Resources/GameData");
    static GameCatalog Load() => GameCatalog.Load(p => File.ReadAllText(Path.Combine(DataDir, p + ".json")));

    // ---------- Data ----------

    [Fact] public void AllGameDataIsValid() => Assert.Equal(new List<string>(), Load().Validate());

    [Fact]
    public void EveryDataFileIsListedInManifest()
    {
        var c = Load();
        Assert.Equal(Directory.GetFiles(DataDir + "/exams", "*.json").Length, c.Exams.Count);
        Assert.Equal(Directory.GetFiles(DataDir + "/dialogues", "*.json").Length, c.Dialogues.Count);
    }

    [Fact]
    public void EveryTextKeyUsedInCodeExists()
    {
        var c = Load();
        var code = string.Join("\n", Directory.GetFiles(Root() + "/Assets/Scripts", "*.cs", SearchOption.AllDirectories).Select(File.ReadAllText));
        var keys = Regex.Matches(code, "\"((?:ui|world|calendar|exam|snpmb|save)\\.[A-Za-z.]+)\"").Select(m => m.Groups[1].Value).Distinct().ToList();
        Assert.True(keys.Count > 25);
        Assert.All(keys, k => Assert.True(c.HasText(k), k));
    }

    // ---------- Validator soal harus menolak soal curang ----------

    static void Rejects(string expected, Action<ExamBank> sabotage)
    {
        var bank = Load().Exams["asas_matematika"];
        Assert.Empty(ExamBankValidator.Validate(bank));
        sabotage(bank);
        Assert.Contains(ExamBankValidator.Validate(bank), e => e.Contains(expected));
    }

    [Fact] public void RejectsLongOption() => Rejects("selisih 20%", b => b.questions[0].options[3].text = "90 tepat");
    [Fact] public void RejectsMissingOption() => Rejects("harus 5 opsi", b => b.questions[0].options.RemoveAt(0));
    [Fact] public void RejectsUnexplainedDistractor() => Rejects("tanpa miskonsepsi", b => b.questions[0].options[0].misconception = "");
    [Fact] public void RejectsDominantKey() => Rejects("maksimal 1", b =>
    {
        var q = b.questions[1];
        (q.options[1], q.options[3]) = (q.options[3], q.options[1]);
        q.answer = "D";
    });
    [Fact] public void RejectsOddOneOutNegation() => Rejects("kata negasi", b =>
    {
        var words = new[] { "Dinda ikut rapat", "Dinda ikut lomba", "Dinda tidak ikut", "Dinda ikut ujian", "Dinda ikut kelas" };
        for (var i = 0; i < 5; i++) b.questions[4].options[i].text = words[i];
    });

    // ---------- Penilaian ----------

    [Fact]
    public void IrtRewardsHardItemsAndIsDeterministic()
    {
        var items = Load().Exams["utbk_penalaran_umum"].questions;
        double S(params int[] right) => CurriculumExamEngine.IrtScore(items, items.Select((_, i) => right.Contains(i)).ToArray());
        Assert.True(S() < S(0) && S(0) < S(4) && S(4) < S(0, 1, 2, 3, 4));
        Assert.Equal(S(1, 2), S(1, 2));
        Assert.InRange(S(0, 1, 2, 3, 4), 500, 1000);
    }

    // ---------- Aturan SNPMB ----------

    [Theory]
    [InlineData("2026", "A", false, 80)]
    [InlineData("2026", "A", true, 90)]
    [InlineData("2026", "C", false, 10)]
    [InlineData("2027", "B", false, 60)]
    [InlineData("2027", "B", true, 70)]
    [InlineData("2027", "C", true, 50)]
    public void QuotaFollowsYearAccreditationAndERapor(string year, string acc, bool eRapor, int expected) =>
        Assert.Equal(expected, SnpmbRulesValidator.EligibleQuota(Load().Rules[year],
            new School { accreditation = acc, usesERapor = eRapor, grade12Students = 200 }));

    static StudyProgram Prog(string level, string province = "X", string id = null) =>
        new StudyProgram { id = id ?? Guid.NewGuid().ToString(), level = level, province = province };

    [Fact]
    public void SnbpRules()
    {
        var c = Load(); var r = c.ActiveRules; var s = c.PlayerSchool;
        var home = Prog("S1", "Jawa Barat"); var away = Prog("S1", "Jawa Timur"); var away2 = Prog("D3", "Bali");
        List<string> Check(bool el, bool tka, params StudyProgram[] p) => SnpmbRulesValidator.CheckSnbp(r, s, el, tka, p);
        Assert.Empty(Check(true, true, away));
        Assert.Empty(Check(true, true, away, home));
        Assert.Equal(new[] { "snpmb.err.homeProvince" }, Check(true, true, away, away2));
        Assert.Equal(new[] { "snpmb.err.noTka" }, Check(true, false, home));
        Assert.Equal(new[] { "snpmb.err.notEligible" }, Check(false, true, home));
        Assert.Contains("snpmb.err.tooMany", Check(true, true, home, away, away2));
        Assert.Contains("snpmb.err.duplicate", Check(true, true, home, home));
        Assert.Contains("snpmb.err.noChoice", Check(true, true));
    }

    [Theory]
    [InlineData("S1", true)]
    [InlineData("S1 S1", true)]
    [InlineData("D4 D4", true)]
    [InlineData("S1 S1 S1", false)]
    [InlineData("S1 S1 D4", true)]
    [InlineData("S1 D4 D4", true)]
    [InlineData("D4 D4 D4", false)]
    [InlineData("D4 D4 D3", true)]
    [InlineData("S1 S1 D4 D4", false)]
    [InlineData("S1 S1 D4 D3", true)]
    [InlineData("S1 D4 D4 D4", false)]
    [InlineData("S1 D4 D4 D3", true)]
    [InlineData("S1 S1 S1 D3", false)]
    [InlineData("D4 D4 D3 D3", false)]
    [InlineData("S1 S1 D4 D3 D3", false)]
    public void SnbtCombinations(string levels, bool ok) =>
        Assert.Equal(ok, SnpmbRulesValidator.CheckSnbt(Load().ActiveRules, false, levels.Split(' ').Select(l => Prog(l)).ToList()).Count == 0);

    [Fact]
    public void RankFallsAsGradesRise()
    {
        var s = Load().PlayerSchool;
        Assert.Equal(1, SnpmbRulesValidator.Rank(s, 100));
        Assert.InRange(SnpmbRulesValidator.Rank(s, s.peerMean), 119, 122);
        Assert.Equal(s.grade12Students, SnpmbRulesValidator.Rank(s, 0));
    }

    // ---------- Save ----------

    [Fact]
    public void SaveRoundTripsAndDetectsTampering()
    {
        var g = new GameSession(Load());
        g.State.flags.Add("x"); g.State.slot = TimeSlot.Sore; g.State.affinity["dimas"] = 42;
        var bytes = SaveCodec.Encode(g.State);
        var back = SaveCodec.Decode(bytes);
        Assert.Equal(42, back.affinity["dimas"]);
        Assert.Equal(TimeSlot.Sore, back.slot);
        Assert.Contains("x", back.flags);
        bytes[60] ^= 1;
        Assert.Throws<InvalidDataException>(() => SaveCodec.Decode(bytes));
        Assert.Throws<InvalidDataException>(() => SaveCodec.Decode(new byte[3]));
    }

    // ---------- Playthrough utuh lewat layar yang sama dengan UI ----------

    sealed class Bot
    {
        public readonly GameSession G = new GameSession(Load());
        readonly bool smart;
        public Bot(bool smart) { this.smart = smart; }

        public void Do(string obj, string interactionId)
        {
            var o = G.Catalog.City.objects.Single(x => x.id == obj);
            var i = G.Available(o).SingleOrDefault(x => x.id == interactionId);
            Assert.True(i != null, $"{obj}/{interactionId} tidak tersedia pada {G.Calendar.Date:d} {G.State.slot}");
            var alone = G.Available(o).Count == 1;
            G.Interact(o);
            if (!alone) Pick(i.label);
            if (i.type != "exam") return;
            foreach (var q in G.Catalog.Exams[i.target].questions)
                G.Screen.Options[smart ? q.AnswerIndex : (q.AnswerIndex + 1) % q.options.Count].Pick();
            Pick("Selesai");
        }
        public void Pick(string start) => G.Screen.Options.First(x => x.Label.StartsWith(start)).Pick();
        public void Until(string ev)
        {
            for (var n = 0; !G.Calendar.IsActive(ev); n++) { Assert.True(n < 20); Do("rumah", "lompat"); Pick("Lanjut"); }
            Assert.Null(G.Screen);
        }
    }

    [Fact]
    public void GoodStudentGetsInThroughSnbp()
    {
        var b = new Bot(true);
        b.Do("sekolah", "formatif");
        Assert.Equal(TimeSlot.Siang, b.G.State.slot);
        b.Until("asts"); b.Do("sekolah", "asts");
        b.Until("tka"); b.Do("sekolah", "tka");
        b.Until("asas"); b.Do("sekolah", "asas");
        b.Until("daftar_snbp");
        Assert.True(b.G.IsEligible);
        b.Do("warnet", "snbp");
        b.Pick("+ S1 Sistem Informasi"); b.Pick("+ S1 Teknik Sipil"); b.Pick("Kirim");
        Assert.Contains("provinsi", b.G.Screen.Body);
        b.Pick("Lanjut"); b.Pick("Hapus");
        b.Pick("+ S1 Sistem Informasi"); b.Pick("+ S1 Ilmu Komunikasi"); b.Pick("Kirim"); b.Pick("Lanjut");
        b.Until("pengumuman_snbp"); b.Do("warnet", "hasil"); b.Pick("Lanjut");
        Assert.Equal("SNBP", b.G.State.admittedVia);
        Assert.Equal("its_si", b.G.State.admittedProgramId);
        Assert.DoesNotContain(b.G.Available(b.G.Catalog.City.objects.Single(o => o.id == "warnet")), i => i.id == "snbt");
    }

    [Fact]
    public void WeakStudentIsIneligibleAndFailsSnbt()
    {
        var b = new Bot(false);
        b.Until("asts"); b.Do("sekolah", "asts");
        Assert.Contains("dipanggil_bk", b.G.State.flags);
        b.Until("tka"); b.Do("sekolah", "tka");
        b.Until("asas"); b.Do("sekolah", "asas");
        b.Until("daftar_snbp"); b.Do("warnet", "snbp"); b.Pick("+ D3 Teknik Kimia"); b.Pick("Kirim");
        Assert.Contains("kuota", b.G.Screen.Body);
        b.Pick("Lanjut"); b.Pick("Tutup");
        b.Do("warnet", "snbt"); b.Pick("+ S1 Teknik Informatika"); b.Pick("Kirim"); b.Pick("Lanjut");
        b.Until("utbk"); b.Do("sekolah", "utbk");
        b.Until("pengumuman_snbt"); b.Do("warnet", "hasil"); b.Pick("Lanjut");
        Assert.Null(b.G.State.admittedProgramId);
        Assert.Contains("gagal_snbt", b.G.State.flags);
    }

    [Fact]
    public void SkippingExamsCountsAsZeroNotAsExempt()
    {
        var b = new Bot(true);
        b.Do("sekolah", "formatif");
        var before = b.G.RaporAverage;
        b.Until("tka");
        Assert.True(b.G.RaporAverage < before);
        b.Until("daftar_snbp");
        Assert.False(b.G.IsEligible);
    }

    [Fact]
    public void DialogueGatesAndEffects()
    {
        var b = new Bot(true);
        b.G.State.slot = TimeSlot.Siang;
        b.Do("npc_dimas", "bicara");
        Assert.DoesNotContain(b.G.Screen.Options, o => o.Label.StartsWith("Kamu lagi"));
        b.Pick("Ayo, aku traktir"); b.Pick("Lanjut");
        Assert.Equal(120000, b.G.State.money);
        Assert.Equal(TimeSlot.Sore, b.G.State.slot);
        b.Do("npc_dimas", "bicara"); b.Pick("Kamu lagi"); b.Pick("Rahasiamu aman"); b.Pick("Lanjut");
        Assert.Contains("rahasia_dimas", b.G.State.flags);
        Assert.Null(b.G.Screen);
    }
}
