using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace AdventurersGuild.Core.Tests
{
    // Catalog, defaults, hair-fit rules, creator mapping and resources for VRoid head accessories.
    public class HeadAccessoryTests
    {
        [Test]
        public void CatalogHasUniqueEntriesAndParsedRarities()
        {
            var all = HeadAccessories.All;
            Assert.GreaterOrEqual(all.Count, 6);

            var ids = new HashSet<string>(System.StringComparer.Ordinal);
            for (int i = 0; i < all.Count; i++)
            {
                var entry = all[i];
                Assert.IsFalse(string.IsNullOrEmpty(entry.Id), $"entry {i}");
                Assert.IsFalse(string.IsNullOrEmpty(entry.Name), entry.Id);
                Assert.IsTrue(ids.Add(entry.Id), $"duplicate id '{entry.Id}'");
                Assert.IsTrue(System.Enum.IsDefined(typeof(Rarity), entry.Rarity), entry.Id);
            }

            var catEars = HeadAccessories.Find("vincha_gato");
            Assert.IsNotNull(catEars);
            Assert.AreEqual(Rarity.Rare, catEars.Rarity);
        }

        [Test]
        public void TheHeadbandHasACopySeatedOnEveryOtherStyle()
        {
            string[] styles = { "rapado", "engominado", "despeinado", "media_melena", "rodetes", "flequillo", "melena", "lacio_largo",
                "alborotado", "lacio_cintura", "melena_larga", "media_melena_larga", "flequillo_largo", "despeinado_largo" };
            foreach (var style in styles)
                foreach (var sex in new[] { "m", "f" })
                    Assert.IsNotNull(Resources.Load<GameObject>($"Personajes/adornos/adorno_vincha_gato_{style}_{sex}"), $"{style} {sex}");
        }

        [Test]
        public void EveryEntryHasBothModelsAndAtLeastOneTexture()
        {
            foreach (var entry in HeadAccessories.All)
            {
                foreach (var sex in new[] { "m", "f" })
                    Assert.IsNotNull(Resources.Load<GameObject>($"Personajes/adornos/adorno_{entry.Id}_{sex}"), $"adorno_{entry.Id}_{sex}");
                Assert.IsNotEmpty(Resources.LoadAll<Texture2D>($"Personajes/adornos/{entry.Id}"), entry.Id);
            }
        }

        [Test]
        public void DefaultsForReturnsExpectedAccessoriesByHairStyle()
        {
            var pigtails = HeadAccessories.DefaultsFor("coletas");
            bool hasCatEars = false;
            for (int i = 0; i < pigtails.Count; i++)
                if (pigtails[i] == "vincha_gato") hasCatEars = true;
            Assert.IsTrue(hasCatEars, "coletas should default to vincha_gato");

            Assert.IsEmpty(HeadAccessories.DefaultsFor("despeinado"));
            CollectionAssert.AreEqual(new[] { "gomitas" }, HeadAccessories.DefaultsFor("trenzas")); // no lazitos over the ties
            Assert.IsEmpty(HeadAccessories.DefaultsFor(null));
        }

        [Test]
        public void FitsRestrictsOnlyTiedAccessories()
        {
            Assert.IsFalse(HeadAccessories.Fits("cinta", "lacio_largo"));
            Assert.IsTrue(HeadAccessories.Fits("cinta", "melena"));
            Assert.IsFalse(HeadAccessories.Fits("coleteros", "lacio_largo"));
            Assert.IsTrue(HeadAccessories.Fits("coleteros", "rodetes"));
            Assert.IsTrue(HeadAccessories.Fits("horquilla", "lacio_largo"));
            Assert.IsTrue(HeadAccessories.Fits("lazos_grandes", "lacio_cintura"));
            Assert.IsFalse(HeadAccessories.Fits("lazos_grandes", "rapado"));
            Assert.IsFalse(HeadAccessories.Fits("lazos_grandes", "melena"));
        }

        [Test]
        public void FromCreatorDeduplicatesAndIgnoresZeroOrOutOfRange()
        {
            var duplicate = new CharacterLook();
            duplicate.Set("hair_accessory", 1);
            duplicate.Set("hair_accessory_2", 1);
            var deduped = HeadAccessories.FromCreator(duplicate);
            Assert.AreEqual(1, deduped.Count);
            Assert.AreEqual(HeadAccessories.All[0].Id, deduped[0]);

            var none = new CharacterLook();
            none.Set("hair_accessory", 0);
            none.Set("hair_accessory_2", 0);
            Assert.IsEmpty(HeadAccessories.FromCreator(none));

            var outOfRange = new CharacterLook();
            outOfRange.Set("hair_accessory", -1);
            outOfRange.Set("hair_accessory_2", HeadAccessories.All.Count + 1);
            Assert.IsEmpty(HeadAccessories.FromCreator(outOfRange));

            Assert.IsEmpty(HeadAccessories.FromCreator(null));
        }
    }
}
