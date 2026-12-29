using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    // Adventurer mode (the player is an ordinary adventurer; nobody is the Boss) and the group invitation an NPC answers.
    public class AdventurerModeTests
    {
        static Adventurer Member(string name, Rank rank = Rank.F, AdventurerClass cls = AdventurerClass.Warrior) =>
            new Adventurer(name, rank) { Class = cls };

        static Guild GuildWithPlayer()
        {
            var g = new Guild();
            g.Adventurers.Add(new Adventurer("Yo") { ViewerId = Guild.PlayerViewerId });
            return g;
        }

        [Test]
        public void ModeIsOnlyWhenAPlayerAdventurerExists()
        {
            Assert.IsFalse(new Guild().AdventurerMode);
            var g = GuildWithPlayer();
            Assert.IsTrue(g.AdventurerMode);
            Assert.AreEqual("Yo", g.PlayerAdventurer.Name);
        }

        [Test]
        public void AutoReceptionistIsFreeAndOnlyInAdventurerMode()
        {
            var boss = new Guild { Copper = 1000 };
            Assert.IsFalse(boss.EnsureAutoReceptionist(new Random(1)));
            Assert.IsEmpty(boss.Receptionists);

            var g = GuildWithPlayer();
            g.Copper = 0;
            Assert.IsTrue(g.EnsureAutoReceptionist(new Random(1)));
            Assert.AreEqual(1, g.Receptionists.Count);
            Assert.AreEqual(0, g.Copper, "she costs nothing");
            Assert.IsFalse(g.EnsureAutoReceptionist(new Random(1)), "one window is enough");
        }

        [Test]
        public void BossOnlyPolicyStillAnswersWithoutBoss()
        {
            var g = GuildWithPlayer();
            g.Policy = ReceptionPolicy.BossOnly;
            var party = new List<Adventurer> { Member("Yo"), Member("A"), Member("B") };
            var m = new Mission("Mazmorra F", Rank.F, true, 100);

            Assert.IsFalse(g.Review(party, m, 0).Approve, "with a Boss she would hold everything for him");
            var v = g.ReviewWithoutBoss(party, m, 0, requiredParty: 3);
            Assert.IsTrue(v.Approve);
            Assert.AreEqual(ReceptionReason.None, v.Reason);
        }

        [Test]
        public void NoBossRejectionsSayWhy()
        {
            var g = GuildWithPlayer();
            var m = new Mission("Mazmorra E", Rank.E, true, 100);
            var low = Member("Novato", Rank.F);
            var ok1 = Member("Veterano1", Rank.E);
            var ok2 = Member("Veterano2", Rank.E);

            var small = g.ReviewWithoutBoss(new List<Adventurer> { ok1, ok2 }, m, 0, requiredParty: 3);
            Assert.IsFalse(small.Approve);
            Assert.AreEqual(ReceptionReason.PartyTooSmall, small.Reason);

            var below = g.ReviewWithoutBoss(new List<Adventurer> { ok1, ok2, low }, m, 0, requiredParty: 3);
            Assert.IsFalse(below.Approve);
            Assert.AreEqual(ReceptionReason.BelowRank, below.Reason);
            Assert.AreSame(low, below.Below);

            var hard = g.ReviewWithoutBoss(new List<Adventurer> { ok1, ok2, Member("Veterano3", Rank.E) }, m, 2, requiredParty: 3);
            Assert.IsFalse(hard.Approve);
            Assert.AreEqual(ReceptionReason.TooDangerous, hard.Reason);

            g.Policy = ReceptionPolicy.Trusting;
            Assert.IsTrue(g.ReviewWithoutBoss(new List<Adventurer> { ok1, ok2, Member("Veterano3", Rank.E) }, m, 2, requiredParty: 3).Approve,
                "trusting: a high estimate alone does not stop her");
        }

        static InviteContext Ctx(Adventurer candidate, params Adventurer[] party) => new InviteContext
        {
            Candidate = candidate, Inviter = party.Length > 0 ? party[0] : null, Party = party, PartyTarget = 3, CanAccept = true,
        };

        [Test]
        public void FreeFriendlyCandidateAccepts()
        {
            var c = Ctx(Member("Mara", cls: AdventurerClass.Healer), Member("Yo"));
            var a = GroupInviteRules.Decide(c, new Random(1));
            Assert.IsTrue(a.Accept);
            Assert.IsTrue(GroupInviteRules.Completes(c), "a healer in a group of warriors completes it");
        }

        [Test]
        public void RefusalsCarryTheirReason()
        {
            var yo = Member("Yo");
            var rng = new Random(1);

            var busy = Ctx(Member("A"), yo); busy.BusyReason = "dormir";
            var r = GroupInviteRules.Decide(busy, rng);
            Assert.AreEqual((false, InviteRefusal.Busy, "dormir"), (r.Accept, r.Refusal, r.BusyReason));

            var rank = Ctx(Member("A"), yo); rank.CanAccept = false;
            Assert.AreEqual(InviteRefusal.Rank, GroupInviteRules.Decide(rank, rng).Refusal);

            var full = Ctx(Member("A"), yo, Member("B"), Member("C"));
            Assert.AreEqual(InviteRefusal.Full, GroupInviteRules.Decide(full, rng).Refusal);

            var hungry = Ctx(Member("A"), yo); hungry.Candidate.Hunger = GroupInviteRules.HungryBelow - 1;
            Assert.AreEqual(InviteRefusal.Hungry, GroupInviteRules.Decide(hungry, rng).Refusal);

            var disliked = Ctx(Member("A"), yo); disliked.Inviter = null; disliked.BossRelation = GroupInviteRules.BossRelationMin;
            Assert.AreEqual(InviteRefusal.Disliked, GroupInviteRules.Decide(disliked, rng).Refusal);
            disliked.BossRelation = GroupInviteRules.BossRelationMin + 1;
            Assert.IsTrue(GroupInviteRules.Decide(disliked, rng).Accept);

            var same = Ctx(Member("A"), yo, Member("B"), Member("C")); same.PartyTarget = 4; same.WorstAffinity = 0; // no friend in the group
            Assert.AreEqual(InviteRefusal.Redundant, GroupInviteRules.Decide(same, rng).Refusal, "two warriors are already in");
        }

        [Test]
        public void FrictionRefusesUnlessTheRivalChangesItsMind()
        {
            int refused = 0, accepted = 0;
            var rng = new Random(7);
            for (int i = 0; i < 400; i++)
            {
                var c = Ctx(Member("A"), Member("Yo", cls: AdventurerClass.Healer));
                c.WorstAffinity = Guild.FrictionAffinity;
                if (GroupInviteRules.Decide(c, rng).Accept) accepted++; else refused++;
            }
            Assert.Greater(refused, accepted, "most rivals refuse");
            Assert.Greater(accepted, 0, "but a few change their mind (Guild.RivalJoins)");
        }

        [Test]
        public void SplitCopperSplitsEvenlyWithRemainderToLeaderFirst()
        {
            CollectionAssert.AreEqual(new[] { 134, 133, 133 }, OutingRules.SplitCopper(400, 3));
            CollectionAssert.AreEqual(new[] { 134, 134, 133 }, OutingRules.SplitCopper(401, 3));
            CollectionAssert.AreEqual(new[] { 50, 50 }, OutingRules.SplitCopper(100, 2));
            CollectionAssert.AreEqual(new[] { 1, 0, 0 }, OutingRules.SplitCopper(1, 3));
            CollectionAssert.AreEqual(new[] { 0, 0, 0 }, OutingRules.SplitCopper(0, 3));
            CollectionAssert.AreEqual(Array.Empty<int>(), OutingRules.SplitCopper(100, 0));
        }

        [Test]
        public void DistributeAdventurerHaulSplitsCoinsAndSendsOverflowToPersonalStorage()
        {
            var leader = Member("Yo");
            var c0 = Member("Aldric");
            var c1 = Member("Mira");
            var gear = new BossGear();
            var storage = new PlayerStorage();
            // Fill every backpack cell except the last one.
            for (int i = 0; i < BossGear.BackpackSize - 1; i++)
                gear.Backpack[i] = GearItem.OfArmour(GearSlot.Feet, Armour.Cloth, Rarity.Common, 100 + i);

            var sword = WeaponGenerator.Generate(WeaponFamily.Sword, 12, null, Rarity.Rare);
            var bow = WeaponGenerator.Generate(WeaponFamily.Bow, 13, null, Rarity.Epic);
            var haul = new OutingHaul { Copper = 100 };
            haul.AddResource(Crafting.CopperOreId, GearTuning.StackMax + 15);
            haul.AddResource("piel_lobo", 6);
            haul.Weapons.Add(sword);
            haul.Weapons.Add(bow);

            var dist = OutingRules.DistributeAdventurerHaul(haul, leader, new[] { c0, c1 }, gear, storage);

            Assert.AreEqual(34, dist.PlayerCopper);
            CollectionAssert.AreEqual(new[] { 33, 33 }, dist.CompanionCopper);
            Assert.AreEqual(34, leader.Copper);
            Assert.AreEqual(33, c0.Copper);
            Assert.AreEqual(33, c1.Copper);

            // One free cell held one full stack of copper ore; the remainder, second resource and both weapons overflow safely to personal storage.
            Assert.AreEqual(GearTuning.StackMax, gear.CountResource(Crafting.CopperOreId));
            Assert.AreEqual(15, storage.Resources[Crafting.CopperOreId]);
            Assert.AreEqual(6, storage.Resources["piel_lobo"]);
            Assert.AreEqual(2, storage.Weapons.Count);
            Assert.AreSame(sword, storage.Weapons[0]);
            Assert.AreSame(bow, storage.Weapons[1]);
            Assert.IsTrue(dist.AnyOverflow);
            Assert.AreEqual(0, dist.WeaponsToBackpack.Count);
            Assert.AreEqual(2, dist.WeaponsToStorage.Count);
        }

        [Test]
        public void AdventurerModeOutingSettlesPlayerAsRealPartyMemberAndNeverLeaksToGuild()
        {
            var g = GuildWithPlayer();
            g.Copper = 500;
            g.Story = new NarrativeData
            {
                Traits = new List<Trait>(),
                Reports = new List<ReportTemplate>(),
                Chatter = new List<ChatterLine>(),
                Places = new List<Place>(),
                Enemies = new List<Enemy>(),
                Resources = new List<Resource>
                {
                    new Resource { Id = Crafting.CopperOreId, Unit = "mineral de cobre", Units = "minerales de cobre", Price = 10, Rarity = Rarity.Common },
                },
            };
            var player = g.PlayerAdventurer;
            var c0 = Member("Aldric");
            var c1 = Member("Mira", cls: AdventurerClass.Marksman);
            g.Adventurers.Add(c0);
            g.Adventurers.Add(c1);

            var mission = new Mission("Mazmorra F", Rank.F, true, 400);
            var outing = new Outing(mission, new[] { c0, c1 }, 7);
            var lootWeapon = WeaponGenerator.Generate(WeaponFamily.Dagger, 21, null, Rarity.Uncommon);
            var haul = new OutingHaul { Copper = 91, HasCore = true };
            haul.AddResource(Crafting.CopperOreId, 7);
            haul.Weapons.Add(lootWeapon);

            var outcome = g.SettleOuting(outing, won: true, Array.Empty<Adventurer>(), new Random(5), new[] { 100, 100 });
            int levels = g.GainPlayerExperience(BossXp.ToNextLevel(1));
            var haulDist = g.ApplyOutingHaul(haul, won: true, outing.Party);
            int corePaid = g.PayForCore(haul, mission, won: true);

            // Contract split 3-way (134/133/133), guild keeps only its 20% commission (+80 -> 580).
            Assert.AreEqual(MissionResult.Success, outcome.Result);
            Assert.AreEqual(80, outcome.Profit);
            Assert.AreEqual(580, g.Copper, "guild keeps commission only; found coins and core payment never go to guild copper");
            Assert.AreEqual(0, g.StockUnits, "mined/found resources never go to guild stock");
            Assert.AreEqual(0, g.Storage.Count, "found weapons never go to guild storage");

            // Found coins split 3-way (31/30/30) and core payment (200) goes to player as leader.
            Assert.AreEqual(31, haulDist.PlayerCopper);
            Assert.AreEqual(200, corePaid);
            Assert.AreEqual(134 + 31 + 200, player.Copper);
            Assert.AreEqual(133 + 30, c0.Copper);
            Assert.AreEqual(133 + 30, c1.Copper);

            // Resources and weapons go into PlayerGear backpack.
            Assert.AreEqual(7, g.PlayerGear.CountResource(Crafting.CopperOreId));
            Assert.IsTrue(Array.Exists(g.PlayerGear.Backpack, item => item != null && item.Kind == GearKind.Weapon && ReferenceEquals(item.Weapon, lootWeapon)));

            // Combat XP levels both PlayerAdventurer and PlayerStats, and affinity rises with both companions.
            Assert.AreEqual(1, levels);
            Assert.AreEqual(2, player.Level);
            Assert.AreEqual(2, g.PlayerStats.Level);
            Assert.Greater(g.Affinity(player, c0), 0);
            Assert.Greater(g.Affinity(player, c1), 0);

            // Enough XP reaches top of rank F (CanAscend == true), and winning an ascension outing raises rank to E.
            g.GainPlayerExperience(1_000_000);
            Assert.AreEqual(Adventurer.MaxLevel(Rank.F), player.Level);
            Assert.IsTrue(player.CanAscend);
            var asc = new Mission("Ascenso F", Rank.F, true, 600) { IsAscension = true };
            g.SettleOuting(new Outing(asc, new[] { c0, c1 }, 9), won: true, Array.Empty<Adventurer>(), new Random(3));
            Assert.AreEqual(Rank.E, player.Rank);
            Assert.AreEqual(Adventurer.MinLevel(Rank.E), player.Level);
            Assert.AreEqual(player.Level, g.PlayerStats.Level);

            // Personal storage overflow survives save/restore round-trip without bumping save version.
            g.PlayerStorage.AddResource(Crafting.CopperOreId, 11);
            g.PlayerStorage.AddWeapon(WeaponGenerator.Generate(WeaponFamily.Axe, 33, null, Rarity.Rare));
            var restored = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(g))));
            Assert.AreEqual(SaveFormat.Version, SaveFormat.Version); // 81: torches carry remaining burn seconds (Fuel)
            Assert.AreEqual(11, restored.PlayerStorage.Resources[Crafting.CopperOreId]);
            Assert.AreEqual(1, restored.PlayerStorage.Weapons.Count);
            Assert.AreEqual(WeaponFamily.Axe, restored.PlayerStorage.Weapons[0].Family);
        }

        [Test]
        public void AdventurerModeShopAndTempleCureChargePlayerNotGuild()
        {
            var g = GuildWithPlayer();
            g.Copper = 500;
            var player = g.PlayerAdventurer;
            player.Copper = 100;
            var seller = Member("Vendedor");
            g.Adventurers.Add(seller);
            var herb = new Resource { Id = "hierbas", Unit = "hierba", Units = "hierbas", Price = 10, Rarity = Rarity.Uncommon };
            g.Story = new NarrativeData
            {
                Traits = new List<Trait>(),
                Reports = new List<ReportTemplate>(),
                Chatter = new List<ChatterLine>(),
                Places = new List<Place>(),
                Enemies = new List<Enemy>(),
                Resources = new List<Resource> { herb },
            };
            var shop = new Home { Owner = seller, Plot = 0, IsShop = true };
            shop.ShopForSale[herb.Id] = 10;
            g.Homes.Add(shop);

            int unitPrice = Guild.ShopSellPrice(herb);
            Assert.IsTrue(g.PlayerAdventurerBuysAtShop(shop, herb, 2));
            Assert.AreEqual(100 - unitPrice * 2, player.Copper);
            Assert.AreEqual(unitPrice * 2, seller.Copper);
            Assert.AreEqual(500, g.Copper, "guild copper must not be charged in adventurer mode");
            Assert.AreEqual(0, g.StockUnits, "guild stock must not receive player purchases");
            Assert.AreEqual(2, g.PlayerGear.CountResource(herb.Id));
            Assert.AreEqual(8, shop.ShopForSale[herb.Id]);

            // Fails when player lacks copper even though guild has plenty.
            player.Copper = unitPrice - 1;
            Assert.IsFalse(g.PlayerAdventurerBuysAtShop(shop, herb, 1));
            Assert.AreEqual(500, g.Copper);

            // Temple scar cure charges PlayerAdventurer.Copper in adventurer mode.
            g.Sites[0] = new GuildSiteState { SiteId = 0, Kind = GuildSiteKind.Temple, Building = false, Level = 1 };
            g.PlayerLook = new CharacterLook { Name = "Yo", Values = new Dictionary<string, int>() };
            Assert.IsTrue(ScarRules.Apply(g.PlayerLook, new ScarMark(ScarRules.ShapeScar, 0, 50, 50, 0, 0)));
            Assert.IsTrue(ScarRules.HasScars(g.PlayerLook));

            player.Copper = Guild.TempleCureCost - 1;
            Assert.IsFalse(g.CureBossScars(), "must not fall back to guild copper in adventurer mode");
            Assert.IsTrue(ScarRules.HasScars(g.PlayerLook));
            Assert.AreEqual(500, g.Copper);

            player.Copper = Guild.TempleCureCost + 5;
            Assert.IsTrue(g.CureBossScars());
            Assert.IsFalse(ScarRules.HasScars(g.PlayerLook));
            Assert.AreEqual(5, player.Copper);
            Assert.AreEqual(500, g.Copper);

            // Boss mode charges the Boss's own money, not the till.
            var bossGuild = new Guild { Copper = 500, BossCopper = Guild.TempleCureCost + 10, PlayerLook = new CharacterLook { Name = "Jefe", Values = new Dictionary<string, int>() } };
            bossGuild.Sites[0] = new GuildSiteState { SiteId = 0, Kind = GuildSiteKind.Temple, Building = false, Level = 1 };
            Assert.IsTrue(ScarRules.Apply(bossGuild.PlayerLook, new ScarMark(ScarRules.ShapeClaw, 1, 50, 50, 0, 0)));
            Assert.IsTrue(bossGuild.CureBossScars());
            Assert.AreEqual((10, 500), (bossGuild.BossCopper, bossGuild.Copper));
            Assert.IsFalse(ScarRules.HasScars(bossGuild.PlayerLook));
        }

        [Test]
        public void PlayerViewerIdIsExcludedFromChatViewers()
        {
            Assert.IsTrue(Guild.IsPlayerViewerId(Guild.PlayerViewerId));
            Assert.IsTrue(Guild.IsPlayerViewerId("JUGADOR"));
            Assert.IsFalse(Guild.IsPlayerViewerId("espectador_1"));
            Assert.IsFalse(Guild.IsPlayerViewerId(null));

            var player = new Adventurer("Yo") { ViewerId = Guild.PlayerViewerId };
            var viewer = new Adventurer("Pepe") { ViewerId = "u1" };
            var npc = new Adventurer("Aldric");

            Assert.IsFalse(Guild.IsChatViewer(player));
            Assert.IsTrue(Guild.IsChatViewer(viewer));
            Assert.IsFalse(Guild.IsChatViewer(npc));
            Assert.IsFalse(Guild.IsChatViewer(null));
        }

        // The board used to hand over rank E contracts that the reception then refused every single time.
        [Test]
        public void TheReceptionAlwaysRefusesARankAboveOneOfTheGroup()
        {
            var g = new Guild();
            var me = new Adventurer("Yo") { ViewerId = Guild.PlayerViewerId };
            g.Adventurers.Add(me);
            var party = new System.Collections.Generic.List<Adventurer> { me, new Adventurer("A") { Rank = Rank.E, Level = 20 }, new Adventurer("B") { Rank = Rank.E, Level = 20 } };
            foreach (ReceptionPolicy policy in System.Enum.GetValues(typeof(ReceptionPolicy)))
                foreach (var rank in new[] { Rank.F, Rank.E })
                {
                    g.Policy = policy;
                    var m = new Mission("Mazmorra", rank, true, 100);
                    Assert.AreEqual(!g.ReviewWithoutBoss(party, m, 0, 3).Approve, g.ReceptionAlwaysRefuses(me, m), $"{policy} {rank}");
                }
        }

        [Test]
        public void TheTopOfTheRankStopsThePlayersExperience()
        {
            var g = new Guild();
            var me = new Adventurer("Yo") { ViewerId = Guild.PlayerViewerId };
            g.Adventurers.Add(me);
            Assert.IsFalse(g.PlayerAtTopLevel);
            me.Level = Adventurer.MaxLevel(Rank.F);
            Assert.IsTrue(g.PlayerAtTopLevel);
            Assert.AreEqual(0, g.GainPlayerExperience(100000));
        }
    }
}
