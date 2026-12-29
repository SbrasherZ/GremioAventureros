using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventurersGuild.Core
{
    public enum Handshake { Done, AlreadyMet, Refused }

    // Adventurer's names and who the player has met. Name stays everyone's identity (memories, saves, seeds); what people read is
    // Adventurer.ShownName (the guild's papers, talks) or Adventurer.WorldName (over the head: nothing before shaking hands).
    public partial class Guild
    {
        public const int HandshakeRelationGain = 5;   // the first handshake, on the relation with the player
        public const int HandshakeRefuseRelation = AngryRelation; // at or under it they leave the hand in the air
        public const int RealNameBossRelation = 15;   // relation with the Boss at which they tell their real name
        public const int RealNameAffinity = CloseAffinity; // the same with an adventurer player
        public const int OutingRelationGain = 4;      // coming back alive from an outing with the Boss

        // Every alias ever given here, by name: unique for good, and those who left or died are still called by theirs.
        internal readonly Dictionary<string, string> aliases = new Dictionary<string, string>(StringComparer.Ordinal);
        public IReadOnlyDictionary<string, string> Aliases => aliases;

        // Taken for good: a newcomer named as someone who died or left would get their surname, alias and face too.
        public HashSet<string> NamesTaken()
        {
            var taken = new HashSet<string>(aliases.Keys, StringComparer.OrdinalIgnoreCase);
            foreach (var a in Adventurers)
                if (a?.Name != null) taken.Add(a.Name);
            return taken;
        }

        // The guild's own adventurers get a surname and an alias (newcomers and older saves); viewers and the player do not.
        public void EnsureNames()
        {
            foreach (var a in Adventurers)
            {
                if (a == null || a.ViewerId != null) continue;
                if (string.IsNullOrEmpty(a.Surname)) a.Surname = NameGen.Surname(new Random(SaveFormat.StableHash(a.Name + "/surname")));
                if (string.IsNullOrEmpty(a.Alias)) a.Alias = NewAlias(a.Name, a.Gender, a.Class, a.Traits);
                aliases[a.Name] = a.Alias;
            }
            // Someone an older save's memories tell of, gone before there were aliases.
            foreach (var a in Adventurers)
            {
                if (a?.Memories == null) continue;
                foreach (var m in a.Memories.Entries)
                    if (!string.IsNullOrEmpty(m.Other) && m.Other != Memory.BossId && !aliases.ContainsKey(m.Other) && ByName(m.Other) == null && NameGen.IsOurs(m.Other))
                        aliases[m.Other] = NewAlias(m.Other, NameGen.StartingGender(m.Other) ?? NameGen.GuessGender(m.Other), null, null);
            }
        }

        string NewAlias(string name, Gender gender, AdventurerClass? c, IReadOnlyList<string> traits)
        {
            if (aliases.TryGetValue(name, out string had)) return had;
            var used = new HashSet<string>(aliases.Values, StringComparer.OrdinalIgnoreCase);
            foreach (var a in Adventurers)
            {
                if (a == null) continue;
                used.Add(a.Name);
                if (!string.IsNullOrEmpty(a.Alias)) used.Add(a.Alias);
            }
            if (!string.IsNullOrEmpty(PlayerLook?.Alias)) used.Add(PlayerLook.Alias);
            return AliasGen.Make(new Random(SaveFormat.StableHash(name + "/alias")), gender, c, traits, Kingdom, used, name);
        }

        Adventurer ByName(string name) => Adventurers.Find(a => a != null && a.Name == name);

        // How people call whoever this name is (a memory's Other), also once they left; a viewer's chat name is its own.
        public string ShownNameOf(string name) =>
            string.IsNullOrEmpty(name) ? name
            : ByName(name) is Adventurer a ? a.ShownName
            : aliases.TryGetValue(name, out string alias) ? alias : name;

        // What others call the player: the adventurer's alias, or the Boss's (empty in older saves).
        public string PlayerShownName => PlayerAdventurer != null ? PlayerAdventurer.ShownName : PlayerLook?.Alias;

        public int RelationWithPlayer(Adventurer a) =>
            a == null ? 0 : PlayerAdventurer is Adventurer me ? Affinity(me, a) : a.BossRelation;

        public Handshake ShakeHands(Adventurer a)
        {
            if (a == null || a == PlayerAdventurer) throw new ArgumentException("Nobody to shake hands with");
            if (a.Met) return Handshake.AlreadyMet;
            if (RelationWithPlayer(a) <= HandshakeRefuseRelation) return Handshake.Refused;
            a.Met = true;
            if (PlayerAdventurer is Adventurer me) SetAffinity(me, a, Affinity(me, a) + HandshakeRelationGain);
            else AddBossRelation(a, HandshakeRelationGain);
            LearnRealName(a);
            return Handshake.Done;
        }

        // What the player knows of someone's character: their own adventurer, whole; of the others, what they found out.
        public IEnumerable<Trait> KnownTraitsOf(Adventurer a) => a == PlayerAdventurer ? TraitsOf(a) : TraitsOf(a).Take(a.TraitsKnown);
        public bool KnowsGoalOf(Adventurer a) => a == PlayerAdventurer || a.GoalKnown;
        public bool KnowsAllOf(Adventurer a) => KnowsGoalOf(a) && KnownTraitsOf(a).Count() == TraitsOf(a).Count();

        // One thing more about them, on the first talk of a day and only after the handshake: a trait, then what they are after,
        // then the other traits. trait: null when it was the goal. False: nothing new.
        public bool LearnAbout(Adventurer a, out Trait trait)
        {
            trait = null;
            if (a == null || !a.Met || KnowsAllOf(a)) return false;
            var next = TraitsOf(a).Skip(a.TraitsKnown).FirstOrDefault();
            if (next != null && (a.GoalKnown || a.TraitsKnown == 0))
            {
                a.TraitsKnown++;
                trait = next;
            }
            else a.GoalKnown = true;
            return true;
        }

        // Once told, a name is not forgotten when the relation cools. True when it was told just now.
        public bool LearnRealName(Adventurer a)
        {
            if (a == null || !a.Met || a.RealNameKnown || string.IsNullOrEmpty(a.Alias)) return false;
            return a.RealNameKnown = RelationWithPlayer(a) >= (PlayerAdventurer != null ? RealNameAffinity : RealNameBossRelation);
        }
    }
}
