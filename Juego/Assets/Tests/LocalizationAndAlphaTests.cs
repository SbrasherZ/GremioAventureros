using System.IO;
using System.Linq;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class LocalizationAndAlphaTests
    {
        [TearDown]
        public void RestoreLanguage() => GameSettings.LanguageOverrideForTest = null;

        [Test]
        public void DefaultLanguageIsSpanish_AndOverrideSwitchesLive()
        {
            Assert.AreEqual(GameLanguage.Spanish, GameSettings.DefaultLanguage);
            GameSettings.LanguageOverrideForTest = null;
            Assert.AreEqual(GameLanguage.Spanish, GameSettings.EffectiveLanguage);
            Assert.IsFalse(Loc.IsEnglish);
            Assert.AreEqual("Opciones", Loc.T("Opciones", "Options"));

            GameSettings.LanguageOverrideForTest = GameLanguage.English;
            Assert.AreEqual(GameLanguage.English, GameSettings.EffectiveLanguage);
            Assert.IsTrue(Loc.IsEnglish);
            Assert.AreEqual("Options", Loc.T("Opciones", "Options"));
        }

        [Test]
        public void DisplayText_GearText_And_ResourceText_TranslateCleanlyToEnglish()
        {
            var story = NarrativeData.Parse(File.ReadAllText("Assets/Resources/Narrativa.json"));
            var guild = new Guild
            {
                Seed = 7,
                Day = 1,
                Story = story,
                PlayerLook = new CharacterLook { Name = "Bruno", Alias = "Mano Firme" },
            };
            var sword = WeaponGenerator.Generate(WeaponFamily.Sword, 17, null, Rarity.Rare);
            var chest = GearItem.OfArmour(GearSlot.Chest, Armour.Plate, Rarity.Rare, seed: 42);

            GameSettings.LanguageOverrideForTest = GameLanguage.Spanish;
            Assert.AreEqual("Raro", DisplayText.Of(Rarity.Rare));
            Assert.AreEqual("Guerrero", DisplayText.Of(AdventurerClass.Warrior));
            Assert.AreEqual("Brazo de Yunque", DisplayText.Of(PassiveId.AnvilArm));
            StringAssert.Contains("hierbas medicinales", ResourceText.Name(guild, "hierbas"));
            string esWeapon = DisplayText.WeaponName(sword);
            string esChest = GearText.Name(chest);

            GameSettings.LanguageOverrideForTest = GameLanguage.English;
            Assert.AreEqual("Rare", DisplayText.Of(Rarity.Rare));
            Assert.AreEqual("Warrior", DisplayText.Of(AdventurerClass.Warrior));
            Assert.AreEqual("Anvil Arm", DisplayText.Of(PassiveId.AnvilArm));
            Assert.AreEqual("Bundles of healing herbs", ResourceText.Name(guild, "hierbas"));
            string enWeapon = DisplayText.WeaponName(sword);
            string enChest = GearText.Name(chest);

            Assert.AreNotEqual(esWeapon, enWeapon);
            Assert.AreNotEqual(esChest, enChest);
            Assert.IsFalse(enWeapon.Contains("é") || enWeapon.Contains("ó") || enWeapon.Contains("ñ"), enWeapon);
            Assert.IsFalse(enChest.Contains("Pechera"), enChest);
        }

        [Test]
        public void AlphaCaps_EnforceLevel20AndMaxRarityRare()
        {
            Assert.AreEqual(20, BossXp.MaxLevel);
            Assert.AreEqual(Rarity.Rare, ArmouryTuning.AlphaMaxRarity);
            Assert.AreEqual(Rarity.Rare, ArmouryTuning.ClampAlphaRarity(Rarity.Epic));
            Assert.AreEqual(Rarity.Rare, ArmouryTuning.ClampAlphaRarity(Rarity.Legendary));
            Assert.AreEqual(Rarity.Rare, ArmouryTuning.ClampAlphaRarity(Rarity.Mythic));

            var adv = new Adventurer("Alba") { Class = AdventurerClass.Warrior, Rank = Rank.S, Level = BossXp.MaxLevel };
            Assert.AreEqual(BossXp.MaxLevel, adv.LevelCap);

            var rng = new System.Random(12345);
            var story = NarrativeData.Parse(File.ReadAllText("Assets/Resources/Narrativa.json"));
            for (int i = 0; i < 80; i++)
            {
                Assert.LessOrEqual(CryptTuning.RollRarityFromSeed(i + 1), Rarity.Rare, $"Zone seed {i + 1}");
                var chest = DungeonLoot.RollChest(Rank.S, DirectorMood.Fair, rng, story, 4);
                Assert.LessOrEqual(chest.Rarity, Rarity.Rare, $"Chest {i + 1}");
                if (chest.Weapon != null)
                    Assert.LessOrEqual(chest.Weapon.Rarity, Rarity.Rare, $"Chest weapon {i + 1}");
                if (chest.Armour != null)
                    Assert.LessOrEqual(chest.Armour.Rarity, Rarity.Rare, $"Chest armour {i + 1}");
            }
        }
    }
}
