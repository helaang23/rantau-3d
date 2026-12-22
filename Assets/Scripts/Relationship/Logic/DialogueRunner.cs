using System;
using System.Collections.Generic;
using System.Linq;
using Rantau.Core;

namespace Rantau.Relationship
{
    [Serializable]
    public class DialogueChoice
    {
        public string text;
        public string next;
        public Condition when = new Condition();
        public Effects effects = new Effects();
    }

    [Serializable]
    public class DialogueNode
    {
        public string id;
        /// <summary>Id NPC, atau "player".</summary>
        public string speaker;
        /// <summary>Dibaca AnimatedScenePlayer nanti: senang, sedih, marah, netral, ...</summary>
        public string expression;
        public string text;
        /// <summary>Dipakai bila tidak ada pilihan; kosong = tamat.</summary>
        public string next;
        public Effects effects = new Effects();
        public List<DialogueChoice> choices = new List<DialogueChoice>();
    }

    [Serializable]
    public class DialogueTree
    {
        public string id;
        public string start;
        public List<DialogueNode> nodes = new List<DialogueNode>();
    }

    public sealed class DialogueRunner
    {
        readonly Dictionary<string, DialogueNode> nodes;
        readonly Func<Condition, bool> check;
        readonly Action<Effects> apply;

        public DialogueNode Current { get; private set; }

        public DialogueRunner(DialogueTree tree, Func<Condition, bool> check, Action<Effects> apply)
        {
            nodes = tree.nodes.ToDictionary(n => n.id);
            this.check = check;
            this.apply = apply;
            Enter(tree.start);
        }

        public IReadOnlyList<DialogueChoice> Choices =>
            Current == null ? new List<DialogueChoice>() : Current.choices.Where(c => check(c.when)).ToList();

        public void Continue() => Enter(Current?.next);

        public void Choose(DialogueChoice choice)
        {
            apply(choice.effects);
            Enter(choice.next);
        }

        void Enter(string id)
        {
            Current = string.IsNullOrEmpty(id) ? null : nodes[id];
            if (Current != null) apply(Current.effects);
        }

        public static List<string> Validate(DialogueTree tree, ISet<string> speakers)
        {
            var errors = new List<string>();
            var byId = tree.nodes.GroupBy(n => n.id).ToDictionary(g => g.Key, g => g.First());
            if (byId.Count != tree.nodes.Count) errors.Add($"{tree.id}: id node ganda");
            if (!byId.ContainsKey(tree.start ?? "")) { errors.Add($"{tree.id}: node awal '{tree.start}' tidak ada"); return errors; }

            var seen = new HashSet<string>();
            var queue = new Queue<string>(new[] { tree.start });
            while (queue.Count > 0)
            {
                var id = queue.Dequeue();
                if (!seen.Add(id)) continue;
                var node = byId[id];
                if (node.speaker != "player" && !speakers.Contains(node.speaker ?? "")) errors.Add($"{tree.id}/{id}: pembicara '{node.speaker}' tidak dikenal");
                if (string.IsNullOrWhiteSpace(node.text)) errors.Add($"{tree.id}/{id}: teks kosong");
                // Pilihan yang semuanya bersyarat bisa mengunci pemain di node ini.
                if (node.choices.Count > 0 && string.IsNullOrEmpty(node.next) && node.choices.All(c => !IsOpen(c.when)))
                    errors.Add($"{tree.id}/{id}: semua pilihan bersyarat tanpa jalan keluar");
                foreach (var next in node.choices.Select(c => c.next).Append(node.next).Where(n => !string.IsNullOrEmpty(n)))
                    if (byId.ContainsKey(next)) queue.Enqueue(next);
                    else errors.Add($"{tree.id}/{id}: tujuan '{next}' tidak ada");
            }
            foreach (var orphan in byId.Keys.Where(k => !seen.Contains(k))) errors.Add($"{tree.id}/{orphan}: node tidak terjangkau");
            return errors;
        }

        static bool IsOpen(Condition c) =>
            c.flagsAll.Count + c.flagsNone.Count + c.slots.Count + c.events.Count + c.minAffinity.Count == 0;
    }
}
