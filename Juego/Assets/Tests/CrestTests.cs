using System;
using System.Linq;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class CrestTests
    {
        [Test]
        public void ThereIsPlentyToChooseFrom()
        {
            Assert.GreaterOrEqual(Enum.GetValues(typeof(CrestShape)).Length, 6);
            Assert.GreaterOrEqual(Enum.GetValues(typeof(CrestField)).Length, 10);
            Assert.GreaterOrEqual(Enum.GetValues(typeof(CrestFigure)).Length, 20);
            Assert.GreaterOrEqual(Enum.GetValues(typeof(CrestBanner)).Length, 5);
            Assert.GreaterOrEqual(CrestTuning.Palette.Length, 12);
            Assert.AreEqual(CrestTuning.Palette.Length, CrestTuning.Palette.Distinct().Count());
        }

        [Test]
        public void EveryFigureIsInOneGroupAndTheOldOnesKeepTheirNumber()
        {
            var all = Enum.GetValues(typeof(CrestFigure)).Cast<CrestFigure>().ToList();
            Assert.AreEqual(100, all.Count);
            var groups = Enum.GetValues(typeof(CrestGroup)).Cast<CrestGroup>().ToList();
            CollectionAssert.AreEquivalent(all, groups.SelectMany(g => CrestRules.Figures(g)));
            foreach (var g in groups)
                foreach (var f in CrestRules.Figures(g)) Assert.AreEqual(g, CrestRules.GroupOf(f));
            Assert.AreEqual((0, 17, 41), ((int)CrestFigure.Lion, (int)CrestFigure.Sword, (int)CrestFigure.Wings), "saves hold the number");
            Assert.AreEqual(100, Enumerable.Range(0, 2000).Select(seed => Crest.FromSeed(seed).Figure).Distinct().Count(), "chance uses them all");
        }

        [Test]
        public void ASeedAlwaysGivesTheSameLegibleCrest()
        {
            for (int seed = 0; seed < 500; seed++)
            {
                var c = Crest.FromSeed(seed);
                Assert.AreEqual(c.Key(), Crest.FromSeed(seed).Key());
                Assert.AreEqual(c.Key(), c.Clone().Normalize().Key(), $"seed {seed} is already normal");
                Assert.IsTrue(CrestRules.FigureColorAllowed(c, c.FigureColor), $"seed {seed}: figure lost on the field");
                Assert.AreNotEqual(c.FieldColor, c.SecondColor, $"seed {seed}");
            }
            Assert.Greater(Enumerable.Range(0, 200).Select(i => Crest.FromSeed(i).Key()).Distinct().Count(), 190);
        }

        [Test]
        public void TheFigureNeverTakesAColourItLiesOn()
        {
            int n = CrestTuning.Palette.Length;
            foreach (CrestField field in Enum.GetValues(typeof(CrestField)))
                for (int count = 1; count <= CrestTuning.MaxCount; count++)
                    for (int size = 0; size < CrestTuning.Sizes; size++)
                        for (int a = 0; a < n; a++)
                            foreach (int figure in new[] { a, (a + 5) % n })
                            {
                                var c = new Crest { Field = field, Count = count, Size = size, FieldColor = a, SecondColor = (a + 5) % n, FigureColor = figure }.Normalize();
                                CollectionAssert.DoesNotContain(CrestRules.ColorsUnderFigure(c), c.FigureColor, $"{field} x{count} size {size}");
                            }
        }

        [Test]
        public void ALowContrastFigureGetsALineRoundItAndAGoodOneDoesNot()
        {
            var faint = new Crest { FieldColor = 4, SecondColor = 1, FigureColor = 15 }.Normalize(); // night blue on sable
            Assert.AreEqual(15, faint.FigureColor, "the choice stands");
            Assert.GreaterOrEqual(CrestRules.OutlineColor(faint), 0);
            Assert.GreaterOrEqual(CrestRules.Contrast(CrestRules.OutlineColor(faint), faint.FigureColor), 4.5);
            Assert.AreEqual(-1, CrestRules.OutlineColor(new Crest { FieldColor = 4, SecondColor = 1, FigureColor = 0 }.Normalize()));
        }

        [Test]
        public void OnlyTheColoursUnderTheFigureCount()
        {
            CollectionAssert.AreEqual(new[] { 2 }, CrestRules.ColorsUnderFigure(new Crest { FieldColor = 2, SecondColor = 0 }), "plain: the second colour is not there");
            CollectionAssert.AreEqual(new[] { 2 }, CrestRules.ColorsUnderFigure(new Crest { Field = CrestField.Chief, FieldColor = 2, SecondColor = 0 }));
            CollectionAssert.AreEquivalent(new[] { 2, 0 }, CrestRules.ColorsUnderFigure(new Crest { Field = CrestField.PerPale, FieldColor = 2, SecondColor = 0 }));
        }

        [Test]
        public void NormalizeMendsWhatASaveShouldNotHold()
        {
            var c = new Crest
            {
                Shape = (CrestShape)99, Field = (CrestField)(-3), Figure = (CrestFigure)900, Banner = (CrestBanner)40, Image = (CrestImage)7,
                Size = 12, Count = 0, FieldColor = -4, SecondColor = 400, FigureColor = -4, BorderColor = 99, ImageFile = "../../save.png",
            }.Normalize();
            Assert.IsTrue(Enum.IsDefined(typeof(CrestShape), c.Shape) && Enum.IsDefined(typeof(CrestField), c.Field)
                && Enum.IsDefined(typeof(CrestFigure), c.Figure) && Enum.IsDefined(typeof(CrestBanner), c.Banner));
            Assert.AreEqual(1, c.Count);
            Assert.AreEqual(CrestTuning.Sizes - 1, c.Size);
            Assert.IsFalse(c.HasImage);
            Assert.IsNull(c.ImageFile, "never a path");
            Assert.AreNotEqual(c.FieldColor, c.FigureColor);
        }

        [TestCase("img_0a1b2c.png", true)]
        [TestCase("a.png", true)]
        [TestCase(".png", false)]
        [TestCase("a/b.png", false)]
        [TestCase("a\\b.png", false)]
        [TestCase("c:a.png", false)]
        [TestCase("..png", false)]
        [TestCase("a.jpg", false)]
        [TestCase("", false)]
        [TestCase(null, false)]
        public void ImageNamesAreBareNames(string name, bool ok) => Assert.AreEqual(ok, CrestRules.IsImageName(name));

        [Test]
        public void TheCrestAndTheDoorSurviveASave()
        {
            var crest = Crest.FromSeed(77);
            crest.Image = CrestImage.Round;
            crest.ImageFile = "img_12ab.png";
            var g = new Guild { Crest = crest, HallDoorClosed = true };
            var again = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(g))));
            Assert.AreEqual(crest.Key(), again.Crest.Key());
            Assert.IsTrue(again.HallDoorClosed);
            Assert.AreNotSame(crest, again.Crest);
        }

        [Test]
        public void AnOlderSaveTakesItsCrestFromTheHallAndOpensItsDoor()
        {
            var data = SaveFormat.Capture(new Guild { Crest = Crest.FromSeed(5), HallDoorClosed = true });
            data.Version = SaveFormat.CrestVersion - 1;
            data.HallSeed = 4321;
            var g = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(data)));
            Assert.AreEqual(Crest.FromSeed(4321).Key(), g.Crest.Key());
            Assert.IsFalse(g.HallDoorClosed, "the entrance starts open");
        }
    }
}
