using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Rantau.Core;
using Rantau.Relationship;

namespace Rantau.UI
{
    [Serializable]
    public class ChatReply
    {
        public string text;
        /// <summary>Balasan NPC setelah pemain memilih; boleh kosong.</summary>
        public string answer;
        public Effects effects = new Effects();
    }

    [Serializable]
    public class ChatThread
    {
        public string id;
        public string npcId;
        public Condition when = new Condition();
        public List<string> messages = new List<string>();
        public List<ChatReply> replies = new List<ChatReply>();
    }

    /// <summary>Isi HP dalam game. Membuka HP tidak memajukan waktu.</summary>
    public sealed class SmartphoneLogic
    {
        static readonly CultureInfo Id = CultureInfo.GetCultureInfo("id-ID");
        readonly GameSession game;

        internal SmartphoneLogic(GameSession game) { this.game = game; }

        GameState State => game.State;
        string T(string key, params object[] args) => game.Catalog.Text(key, args);

        /// <summary>Obrolan yang syaratnya terpenuhi masuk sekali dan menetap, walau syaratnya kemudian berubah.</summary>
        internal void ReceiveChats()
        {
            foreach (var c in game.Catalog.Chats)
                if (!State.chats.ContainsKey(c.id) && game.Check(c.when)) State.chats[c.id] = -1;
        }

        IEnumerable<ChatThread> Received(string npcId) =>
            game.Catalog.Chats.Where(c => c.npcId == npcId && State.chats.ContainsKey(c.id));

        int Unread(string npcId) => Received(npcId).Count(c => State.chats[c.id] < 0);
        public int UnreadTotal => game.Catalog.Npcs.Keys.Sum(Unread);

        public void Open()
        {
            if (game.Screen == null) Home();
        }

        void Home()
        {
            var s = Page(T("phone.home"), T("phone.date", LongDate(game.Calendar.Date), State.slot));
            s.AppGrid = true;
            void App(string label, string color, Action open)
            {
                var o = GameSession.Option(label, open);
                o.Color = color;
                s.Options.Add(o);
            }
            App(T("phone.map"), "#3BA776", Map);
            App(T("phone.status"), "#7A5CC7", Status);
            App(UnreadTotal > 0 ? T("phone.chatUnread", UnreadTotal) : T("phone.chat"), "#2AA85B", Chats);
            App(T("phone.calendar"), "#D9534F", CalendarApp);
            App(T("phone.wallet"), "#2F7FC1", Wallet);
            App(T("ui.close"), "#4A5160", game.Close);
            game.Show(s);
        }

        void Map()
        {
            var s = Page(T("phone.map"), T("map.here", game.City.name, game.City.province));
            s.Map = game.City;
            foreach (var v in game.Catalog.Vehicles.Values.Where(v => v.id != State.vehicleId))
                s.Options.Add(GameSession.Option(T("map.vehicle", v.name), () => { State.vehicleId = v.id; game.Commit(); Map(); }));
            foreach (var c in game.Catalog.Cities.Values.Where(c => c.id != State.cityId))
            {
                var cost = game.TravelCost(c);
                s.Options.Add(GameSession.Option(cost == 0 ? T("map.home", c.name) : T("map.travel", c.name, Rupiah(cost)), () =>
                {
                    if (game.TravelTo(c.id)) return;
                    var no = Page(T("phone.map"), T("map.noMoney", Rupiah(cost), Rupiah(State.money)));
                    Back(no, Map);
                }));
            }
            Back(s, Home);
        }

        void Status()
        {
            var lines = Stats.All.Select(n => T("status.line", T("stat." + n), State.stats[n])).ToList();
            lines.Add(T("status.money", Rupiah(State.money)));
            lines.Add("");
            lines.Add(T("status.education", T("stage." + State.educationStage), game.RaporAverage.ToString("0.00", Id), game.Rank));
            lines.Add("");
            lines.Add(T("status.relations"));
            lines.AddRange(game.Catalog.Npcs.Values.Select(n => T("status.npc", n.name, n.role, AffinitySystem.Get(State, n.id))));
            Back(Page(State.profile.name, string.Join("\n", lines)), Home);
        }

        void Chats()
        {
            var contacts = game.Catalog.Npcs.Values.Where(n => Received(n.id).Any()).ToList();
            var s = Page(T("phone.chat"), T(contacts.Count == 0 ? "chat.empty" : "chat.pick"));
            foreach (var n in contacts)
            {
                var unread = Unread(n.id);
                var o = GameSession.Option(unread > 0 ? T("chat.contactUnread", n.name, unread) : n.name, () => Chat(n));
                o.Color = n.color;
                s.Options.Add(o);
            }
            Back(s, Home);
        }

        void Chat(NpcProfile npc)
        {
            var log = new List<string>();
            ChatThread pending = null;
            foreach (var c in Received(npc.id))
            {
                log.AddRange(c.messages.Select(m => npc.name + ": " + Fill(m)));
                // Pesan tanpa balasan dianggap terbaca begitu dibuka.
                if (c.replies.Count == 0) { State.chats[c.id] = 0; continue; }
                var picked = State.chats[c.id];
                if (picked < 0) { pending = c; break; }
                if (picked >= c.replies.Count) continue;
                log.Add(T("chat.you", Fill(c.replies[picked].text)));
                if (!string.IsNullOrEmpty(c.replies[picked].answer)) log.Add(npc.name + ": " + Fill(c.replies[picked].answer));
            }
            var s = Page(npc.name, string.Join("\n\n", log));
            if (pending != null)
                for (var i = 0; i < pending.replies.Count; i++)
                {
                    var index = i;
                    s.Options.Add(GameSession.Option(Fill(pending.replies[i].text), () =>
                    {
                        State.chats[pending.id] = index;
                        game.Apply(pending.replies[index].effects);
                        ReceiveChats();
                        game.Commit();
                        Chat(npc);
                    }));
                }
            Back(s, Chats);
        }

        void CalendarApp()
        {
            var cal = game.Calendar;
            var lines = new List<string>
            {
                T("calendar.semester", T(cal.IsOddSemester ? "calendar.odd" : "calendar.even"), cal.AcademicYear),
                LongDate(cal.Date) + ", " + State.slot,
                ""
            };
            foreach (var e in cal.Upcoming)
            {
                var days = cal.DaysUntil(e);
                lines.Add(days <= 0 ? T("calendar.active", e.label, LongDate(TimeSystem.Parse(e.end)))
                                    : T("calendar.in", e.label, LongDate(TimeSystem.Parse(e.start)), days));
            }
            Back(Page(T("phone.calendar"), string.Join("\n", lines)), Home);
        }

        void Wallet()
        {
            var lines = new List<string> { T("wallet.balance", Rupiah(State.money)), "" };
            if (State.ledger.Count == 0) lines.Add(T("wallet.empty"));
            foreach (var t in Enumerable.Reverse(State.ledger))
                lines.Add($"{TimeSystem.Parse(game.Catalog.Profile.startDate).AddDays(t.day).ToString("d MMM", Id)}  {(t.amount > 0 ? "+" : "-")}Rp{Rupiah(Math.Abs(t.amount))}  {t.label}");
            Back(Page(T("phone.wallet"), string.Join("\n", lines)), Home);
        }

        string Fill(string text) => text.Replace("{nama}", State.profile.name);
        static string Rupiah(long v) => v.ToString("N0", Id);
        static string LongDate(DateTime d) => d.ToString("d MMMM yyyy", Id);
        static ScreenContent Page(string title, string body) => new ScreenContent { OnPhone = true, Title = title, Body = body };

        void Back(ScreenContent s, Action back)
        {
            s.Options.Add(GameSession.Option(T("ui.back"), back));
            game.Show(s);
        }
    }
}
