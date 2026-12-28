using System.Linq;
using NUnit.Framework;

// The stockings under the school skirt (StockingCatalog.School): always some, always the same for her, every length and tone.
public class SchoolStockingTests
{
    [Test]
    public void EverySeedWearsStockingsAndAllKindsComeUp()
    {
        var all = Enumerable.Range(0, 1000).Select(StockingCatalog.School).ToList();
        Assert.IsTrue(all.All(s => s.Color.a > 0.5f), "bare legs");
        Assert.AreEqual(StockingCatalog.School(77), StockingCatalog.School(77));
        foreach (float top in new[] { StockingCatalog.SchoolAnkleTop, StockingCatalog.CrewSockTop, StockingCatalog.KneeSockTop, StockingCatalog.OverKneeLowTop })
        {
            var of = all.Where(s => !s.Tights && s.Top == top).ToList();
            Assert.IsTrue(of.Any(s => s.Color.g > 0.5f) && of.Any(s => s.Color.g < 0.5f), $"white and dark at {top} m");
        }
        Assert.IsTrue(all.Any(s => s.Loose), "loose socks");
        Assert.IsTrue(all.Any(s => s.Tights && s.Color.g > 0.5f) && all.Any(s => s.Tights && s.Color.g < 0.5f), "white and dark tights");
    }
}
