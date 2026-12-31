using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Json;
using System.Text;

namespace AdventurersGuild.Core
{
    // From smaller to bigger news: the biggest of the day goes on the front page.
    public enum GazetteKind { Advert, Injured, Failure, Newcomer, Victory, Breakup, Left, Home, Couple, Find, RankUp, Death }

    public class GazetteLine
    {
        public string Kind;
        public bool Group;                               // only for a party of two or more
        public string TitleEs, TextEs, TitleEn, TextEn;  // slots as in Narrativa.json: {A} who, {B} the partner, {G} the party, {M} contract, {X} find, {K} rank
    }

    public class GazetteData
    {
        public List<GazetteLine> Lines = new List<GazetteLine>();

        public static GazetteData Parse(string json)
        {
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes((json ?? "").TrimStart('\uFEFF')));
            var d = (GazetteData)new DataContractJsonSerializer(typeof(GazetteData)).ReadObject(stream) ?? new GazetteData();
            d.Lines = (d.Lines ?? new List<GazetteLine>()).FindAll(l => l != null && Enum.TryParse<GazetteKind>(l.Kind, out _)
                && new[] { l.TitleEs, l.TextEs, l.TitleEn, l.TextEn }.All(t => !string.IsNullOrWhiteSpace(t)));
            return d;
        }
    }

    public sealed class GazetteArticle
    {
        public GazetteKind Kind;
        public Adventurer Who; // whose face goes with it; null: nobody's
        public string TitleEs, TextEs, TitleEn, TextEn;
        public string Title(bool english) => english ? TitleEn : TitleEs;
        public string Text(bool english) => english ? TextEn : TextEs;
    }

    public sealed class GazetteIssue
    {
        public int Number, Day; // the day it tells: the one that has just ended
        public GazetteArticle Front, Advert;
        public readonly List<GazetteArticle> Briefs = new List<GazetteArticle>();
        public int Done, Failed, Arrived; // contracts of the day, and who joined the guild
    }

    /// <summary>
    /// The guild's paper: at dawn it tells the day that ended, from what really happened. It only looks (what the guild was the dawn
    /// before, and the missions that came back), so it changes no rule and is not saved: after loading, the first issue tells since then.
    /// </summary>
    public sealed class Gazette
    {
        public const int Briefs = 3, MinNews = 1; // a day with less than MinNews has no paper
        const int RecentMemory = 24;

        sealed class Seen { public Rank Rank; public Adventurer Partner; public bool House, Hurt; }
        sealed class Item { public GazetteKind Kind; public Adventurer Who; public bool Group; public Dictionary<string, string> Slots; }

        readonly GazetteData data;
        readonly Queue<GazetteLine> recent = new Queue<GazetteLine>();
        readonly List<Item> heard = new List<Item>();
        Dictionary<Adventurer, Seen> before;
        int done, failed, number;

        public Gazette(GazetteData data) { this.data = data ?? new GazetteData(); }

        public Guild Of { get; private set; }
        public GazetteIssue Last { get; private set; }

        /// <summary>Starts to look at this guild. Again for another one: a new game, or another save.</summary>
        public void Begin(Guild g)
        {
            Of = g;
            Last = null;
            number = 0;
            Look();
        }

        /// <summary>The same guild read again from its save, as after an outing in person: the paper goes on where it was.</summary>
        public void Follow(Guild g)
        {
            if (g == Of) return;
            if (g == null || Of == null || Of.Seed != g.Seed)
            {
                Begin(g);
                return;
            }
            var now = g.Adventurers.Where(a => a != null).ToList();
            Adventurer Same(Adventurer a) => a == null ? null : now.Find(n => n.Name == a.Name) ?? a;
            var seen = new Dictionary<Adventurer, Seen>();
            foreach (var (a, was) in before.Select(p => (Same(p.Key), p.Value)))
            {
                was.Partner = Same(was.Partner);
                seen[a] = was;
            }
            before = seen;
            foreach (var i in heard) i.Who = Same(i.Who);
            if (Last != null) foreach (var article in Last.Briefs.Append(Last.Front)) article.Who = Same(article.Who);
            Of = g;
        }

        void Look()
        {
            heard.Clear();
            done = failed = 0;
            before = Of?.Adventurers.Where(a => a != null).Distinct().ToDictionary(a => a, See);
        }

        Seen See(Adventurer a) => new Seen { Rank = a.Rank, Partner = Of.PartnerOf(a), House = Of.HomeOf(a) is Home h && h.Stage >= HomeStage.Cottage, Hurt = Of.IsInjured(a) };

        /// <summary>A mission that came back. boss: the Boss's name if he led it in person; he is not one of the party.</summary>
        public void Hear(MissionReport r, string boss = null)
        {
            if (Of == null || r?.Mission == null || r.Outcome == null || r.Mission.Personal || r.Party == null || r.Party.Count == 0 && boss == null) return;
            bool won = r.Outcome.Result == MissionResult.Success;
            if (won) done++; else if (r.Outcome.Result != MissionResult.Partial) failed++;
            var names = r.Party.Select(a => a.ShownName).ToList();
            if (boss != null) names.Insert(0, boss);
            var slots = new Dictionary<string, string> { ["A"] = names[0], ["G"] = Narrator.Names(names), ["M"] = r.Mission.Name };
            foreach (var f in r.Found)
                if (f.rarity >= GuildNews.RareLootFrom)
                    heard.Add(new Item { Kind = GazetteKind.Find, Who = f.who, Slots = new Dictionary<string, string>(slots) { ["A"] = f.who.ShownName, ["X"] = f.weapon } });
            foreach (var a in r.Outcome.Dead)
                heard.Add(new Item { Kind = GazetteKind.Death, Who = a, Slots = new Dictionary<string, string>(slots) { ["A"] = a.ShownName } });
            if (r.Mission.IsAscension || r.Outcome.Dead.Count > 0 || r.Outcome.Result == MissionResult.Partial) return; // told by the rank, or no day for jokes
            heard.Add(new Item { Kind = won ? GazetteKind.Victory : GazetteKind.Failure, Who = boss == null ? r.Party[0] : null, Group = names.Count > 1, Slots = slots });
        }

        /// <summary>A moderator renamed somebody (newName) or took them out (newName null): no page, printed or to come, keeps that name.</summary>
        public void ScrubName(string oldName, string newName, string removedText)
        {
            if (string.IsNullOrEmpty(oldName)) return;
            string Clean(string text) => text == null ? null : ActivityLog.ReplaceWholeWord(text, oldName, newName ?? removedText);
            if (newName == null)
            {
                heard.RemoveAll(i => i.Who?.Name == oldName);
                if (before != null) foreach (var gone in before.Keys.Where(a => a.Name == oldName).ToList()) before.Remove(gone); // no farewell on the front page
            }
            foreach (var i in heard)
                foreach (var slot in i.Slots.Keys.ToList()) i.Slots[slot] = Clean(i.Slots[slot]);
            if (Last == null) return;
            foreach (var article in Last.Briefs.Append(Last.Front))
            {
                (article.TitleEs, article.TextEs, article.TitleEn, article.TextEn) = (Clean(article.TitleEs), Clean(article.TextEs), Clean(article.TitleEn), Clean(article.TextEn));
                if (newName == null && article.Who?.Name == oldName) article.Who = null;
            }
        }

        /// <summary>At dawn. Null when nothing worth telling happened. Then it starts to look at the new day.</summary>
        public GazetteIssue Print(int dayTold, Random rng)
        {
            if (Of == null) return null;
            var items = new List<Item>(heard);
            int arrived = 0;
            var told = new HashSet<Adventurer>();
            var now = Of.Adventurers.Where(a => a != null).Distinct().ToList();
            void Add(GazetteKind kind, Adventurer a, params (string slot, string value)[] more)
            {
                var s = new Dictionary<string, string> { ["A"] = a.ShownName };
                foreach (var (slot, value) in more) s[slot] = value;
                items.Add(new Item { Kind = kind, Who = a, Slots = s });
            }
            foreach (var a in now)
            {
                if (!before.TryGetValue(a, out var was)) { arrived++; Add(GazetteKind.Newcomer, a); continue; }
                var here = See(a);
                if (here.Rank > was.Rank) Add(GazetteKind.RankUp, a, ("K", a.Rank.ToString()));
                if (here.House && !was.House) Add(GazetteKind.Home, a);
                if (here.Hurt && !was.Hurt) Add(GazetteKind.Injured, a);
                if (here.Partner != was.Partner && told.Add(a))
                {
                    if (here.Partner != null && told.Add(here.Partner)) Add(GazetteKind.Couple, a, ("B", here.Partner.ShownName));
                    else if (here.Partner == null && now.Contains(was.Partner) && told.Add(was.Partner)) Add(GazetteKind.Breakup, a, ("B", was.Partner.ShownName));
                }
            }
            foreach (var gone in before.Keys)
                if (!now.Contains(gone) && !items.Exists(i => i.Kind == GazetteKind.Death && i.Who == gone)) Add(GazetteKind.Left, gone);

            GazetteIssue issue = null;
            if (items.Count >= MinNews)
            {
                issue = new GazetteIssue { Day = dayTold, Done = done, Failed = failed, Arrived = arrived };
                var kinds = new Dictionary<GazetteKind, int>();
                // Bigger first; of the same size, any. A second one of a kind waits for the other kinds.
                foreach (var item in items.OrderBy(_ => rng.Next()).OrderByDescending(i => i.Kind).ToList()
                    .Select(i => (i, turn: kinds[i.Kind] = kinds.TryGetValue(i.Kind, out int n) ? n + 1 : 0)).ToList()
                    .OrderBy(x => x.turn).ThenByDescending(x => x.i.Kind).Select(x => x.i))
                {
                    if (issue.Front != null && issue.Briefs.Count >= Briefs) break;
                    var article = Write(item, rng);
                    if (article == null) continue;
                    if (issue.Front == null) issue.Front = article; else issue.Briefs.Add(article);
                }
                if (issue.Front == null) issue = null;
                else
                {
                    if (issue.Front.Kind != GazetteKind.Death) issue.Advert = Write(new Item { Kind = GazetteKind.Advert, Slots = new Dictionary<string, string>() }, rng);
                    issue.Number = ++number;
                    Last = issue;
                }
            }
            Look();
            return issue;
        }

        GazetteArticle Write(Item item, Random rng)
        {
            string kind = item.Kind.ToString();
            var fit = data.Lines.FindAll(l => l.Kind == kind && l.Group == item.Group && Narrator.Fill(l.TitleEs + l.TextEs + l.TitleEn + l.TextEn, item.Slots) != null);
            if (fit.Count == 0) return null;
            var fresh = fit.FindAll(l => !recent.Contains(l));
            var line = (fresh.Count > 0 ? fresh : fit)[rng.Next(fresh.Count > 0 ? fresh.Count : fit.Count)];
            recent.Enqueue(line);
            while (recent.Count > RecentMemory) recent.Dequeue();
            string Es(string t) => SpanishText.Polish(Narrator.Fill(t, item.Slots));
            return new GazetteArticle { Kind = item.Kind, Who = item.Who, TitleEs = Es(line.TitleEs), TextEs = Es(line.TextEs), TitleEn = Narrator.Fill(line.TitleEn, item.Slots), TextEn = Narrator.Fill(line.TextEn, item.Slots) };
        }
    }
}
