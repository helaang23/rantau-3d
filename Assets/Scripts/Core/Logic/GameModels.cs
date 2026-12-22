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
        public long money;
    }

    [Serializable]
    public class PlayerProfile
    {
        public string name;
        public string schoolId;
        public long startMoney;
        public string startDate;
        public string examYear;
        /// <summary>Rata-rata rapor semester 1-4, sebelum game dimulai.</summary>
        public List<double> priorSemesters = new List<double>();
        public Dictionary<string, int> startAffinity = new Dictionary<string, int>();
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
        /// <summary>building | npc | ground | tree</summary>
        public string kind;
        public string color;
        public float[] position;
        public float[] size;
        public List<Interaction> interactions = new List<Interaction>();
    }

    [Serializable]
    public class CityData
    {
        public string id;
        public string name;
        public string province;
        public float[] playerSpawn;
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

    /// <summary>Seluruh progres pemain. Inilah satu-satunya objek yang disimpan ke file save.</summary>
    [Serializable]
    public class GameState
    {
        public int version = 1;
        public string playerName;
        public int day;
        public TimeSlot slot;
        public long money;
        public Dictionary<string, int> affinity = new Dictionary<string, int>();
        public SortedSet<string> flags = new SortedSet<string>();
        public List<ExamAttempt> exams = new List<ExamAttempt>();
        public List<string> snbpChoices = new List<string>();
        public List<string> snbtChoices = new List<string>();
        public string admittedProgramId;
        public string admittedVia;
    }
}
