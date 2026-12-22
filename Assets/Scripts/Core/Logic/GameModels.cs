using System;
using System.Collections.Generic;

namespace Rantau.Core
{
    public enum TimeSlot { Pagi, Siang, Sore, Malam }

    /// <summary>Syarat yang dipakai bersama oleh interaksi dunia dan pilihan dialog.</summary>
    [Serializable]
    public class Condition
    {
        public List<string> flagsAll = new List<string>();
        public List<string> flagsNone = new List<string>();
        public List<TimeSlot> slots = new List<TimeSlot>();
        /// <summary>Id event kalender; terpenuhi bila salah satunya sedang berlangsung.</summary>
        public List<string> events = new List<string>();
        public Dictionary<string, int> minAffinity = new Dictionary<string, int>();
    }

    [Serializable]
    public class Effects
    {
        public List<string> setFlags = new List<string>();
        public List<string> clearFlags = new List<string>();
        public Dictionary<string, int> affinity = new Dictionary<string, int>();
        /// <summary>Nama statistik dari Stats.All ke perubahannya.</summary>
        public Dictionary<string, int> stats = new Dictionary<string, int>();
        public long money;
        /// <summary>Keterangan di riwayat Dompet. Wajib bila money tidak nol.</summary>
        public string moneyLabel;
    }

    [Serializable]
    public class PlayerProfile
    {
        public string name;
        public string schoolId;
        public string homeCity;
        public string startVehicle;
        public long startMoney;
        public string startDate;
        public string examYear;
        /// <summary>Rata-rata rapor semester 1-4, sebelum game dimulai.</summary>
        public List<double> priorSemesters = new List<double>();
        public Dictionary<string, int> startAffinity = new Dictionary<string, int>();
        public Dictionary<string, int> startStats = new Dictionary<string, int>();
    }

    [Serializable]
    public class CalendarEvent
    {
        public string id;
        public string label;
        public string start;
        public string end;
        public string source;
    }

    [Serializable]
    public class NpcProfile
    {
        public string id;
        public string name;
        public string role;
        public string color;
    }

    [Serializable]
    public class Interaction
    {
        public string id;
        public string label;
        /// <summary>dialogue | exam | nextSlot | skipToEvent | snbp | snbt | results</summary>
        public string type;
        public string target;
        public Condition when = new Condition();
        public bool advancesTime;
    }

    [Serializable]
    public class WorldObject
    {
        public string id;
        public string label;
        public string npcId;
        /// <summary>building | npc | ground | road | tree | neon</summary>
        public string kind;
        public string color;
        public float[] position;
        public float[] size;
        public List<Interaction> interactions = new List<Interaction>();
    }

    [Serializable]
    public class StreetLamp
    {
        public float[] position;
        public string color;
    }

    [Serializable]
    public class CityData
    {
        public string id;
        public string name;
        public string province;
        public float[] playerSpawn;
        /// <summary>Ongkos dari kota asal. Pulang gratis, supaya pemain tidak pernah terdampar.</summary>
        public long travelCost;
        public List<StreetLamp> lamps = new List<StreetLamp>();
        public List<WorldObject> objects = new List<WorldObject>();
    }

    [Serializable]
    public class ExamAttempt
    {
        public string bankId;
        public string type;
        public int correct;
        public int total;
        /// <summary>0-100 untuk ujian biasa, skala UTBK (200-1000) untuk IRT.</summary>
        public double score;
        public int day;
    }

    [Serializable]
    public class Transaction
    {
        public int day;
        public string label;
        public long amount;
    }

    /// <summary>Profil MC yang tersimpan; nilai awalnya dari player.json.</summary>
    [Serializable]
    public class McProfile
    {
        public string name;
        public string schoolId;
        public string homeCity;
    }

    public static class Stats
    {
        public const string Akademik = "Akademik", Karisma = "Karisma", Stamina = "Stamina",
                            Moral = "Moral", Aktivisme = "Aktivisme";
        /// <summary>Skala 0-100. Statistik keenam, Keuangan, adalah saldo rupiah di GameState.money.</summary>
        public static readonly string[] All = { Akademik, Karisma, Stamina, Moral, Aktivisme };
    }

    /// <summary>Seluruh progres pemain. Inilah satu-satunya objek yang disimpan ke file save.</summary>
    [Serializable]
    public class GameState
    {
        public const int CurrentVersion = 2;
        public int version = CurrentVersion;
        public McProfile profile;
        public string cityId;
        public Dictionary<string, int> stats = new Dictionary<string, int>();
        public int day;
        public TimeSlot slot;
        public long money;
        public List<Transaction> ledger = new List<Transaction>();
        public string vehicleId;
        /// <summary>Id obrolan yang sudah masuk ke indeks balasan; -1 = belum dibalas.</summary>
        public Dictionary<string, int> chats = new Dictionary<string, int>();
        public Dictionary<string, int> affinity = new Dictionary<string, int>();
        public SortedSet<string> flags = new SortedSet<string>();
        /// <summary>SMA_XII | LOLOS_PTN | GAGAL_SELEKSI</summary>
        public string educationStage = "SMA_XII";
        public List<ExamAttempt> exams = new List<ExamAttempt>();
        public List<string> snbpChoices = new List<string>();
        public List<string> snbtChoices = new List<string>();
        public string admittedProgramId;
        public string admittedVia;
    }
}
