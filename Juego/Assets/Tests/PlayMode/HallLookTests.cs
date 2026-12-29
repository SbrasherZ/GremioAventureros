using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// The approved look stays in the hall and only there; the people in it have a shadow; the motes in the air are soft.
public class HallLookTests : GuildSceneFixture
{
    const string Look = "Gremio/SalonPintado";

    static bool Opaque(Material m) => m && m.renderQueue < 3000;

    [UnityTest]
    public IEnumerator OnlyTheHallWearsTheLook()
    {
        yield return null;
        var hall = Object.FindAnyObjectByType<HallLook>();
        Assert.IsTrue(hall, "the hall carries its look");
        foreach (string part in new[] { "Edificio", "Tejado" })
            foreach (var r in hall.transform.Find(part).GetComponentsInChildren<MeshRenderer>())
                foreach (var m in r.sharedMaterials.Where(Opaque))
                    Assert.AreEqual(Look, m.shader.name, $"{part}: {m.name}");
        int outside = 0;
        foreach (var r in Object.FindObjectsByType<MeshRenderer>())
        {
            if (!r.sharedMaterials.Any(m => m && m.shader.name == Look)) continue;
            if (!r.transform.IsChildOf(hall.transform) && !GuildHall.IsInBuilding(r.bounds.center, 1f)) outside++;
        }
        Assert.AreEqual(0, outside, "pieces outside the hall with the hall's look");
    }

    [UnityTest]
    public IEnumerator ALampOfTheHallCastsShadowsPastTheBeams()
    {
        yield return null;
        var key = Object.FindAnyObjectByType<HallLook>().GetComponentsInChildren<Light>().Single(l => l.type == LightType.Spot);
        Assert.AreNotEqual(LightShadows.None, key.shadows);
        Assert.Less(key.transform.position.y - key.shadowNearPlane, 3.85f, "under the beams, which end at 3.85 m");
        Assert.Greater(key.transform.position.y - key.shadowNearPlane, 2.2f, "over the heads");
    }

    [UnityTest]
    public IEnumerator PeopleInTheHallAreGivenAShadowOnTheFloor()
    {
        yield return new WaitForSecondsRealtime(1f);
        int inside = Object.FindObjectsByType<AdventurerFigure>().Count(f => f.isActiveAndEnabled && GuildHall.IsInBuilding(f.transform.position));
        Assert.Greater(inside, 0, "someone is in the hall");
        Assert.AreEqual(Mathf.Min(inside, HallLook.MaxFeet), (int)Shader.GetGlobalVector("_HallFeetLook").x);
    }

    [Test]
    public void AShadowReachesAwayFromTheLampOnlyWhereTheLampCastsNone()
    {
        var lamp = new Vector3(-3f, 5.6f, 5f);
        var cast = HallLook.Foot(new Vector3(1f, 1f, 5f), lamp, cast: true);
        Assert.Greater(cast.z, 0.5f, "away from the lamp, to the east");
        Assert.AreEqual(0f, cast.w, 1e-4f);
        var touch = HallLook.Foot(new Vector3(1f, 1f, 5f), lamp, cast: false);
        Assert.AreEqual(new Vector4(1f, 5f, 0f, 0f), touch);
    }

    // The hall's own desk, and one placed from the build menu: the Boss sat looking at the wall.
    [UnityTest]
    public IEnumerator TheBossSitsFacingHisDesk()
    {
        yield return null;
        void Check(Transform desk, string which)
        {
            var to = desk.position - GuildHall.BossSeat.transform.position;
            to.y = 0f;
            Assert.Greater(Vector3.Dot(GuildHall.BossSeat.transform.forward, to.normalized), 0.9f, which);
            float Away(string part) => Vector3.Distance(desk.GetComponentsInChildren<Renderer>().First(r => r.name.StartsWith(part)).bounds.center, GuildHall.BossSeat.transform.position);
            Assert.Less(Away("Drawer_"), Away("CrestShield"), $"{which}: the drawers on the Boss's side, the crest on the visitors'");
        }
        string name = Furniture.Names[(int)FurnitureType.BossDesk];
        Check(Object.FindObjectsByType<Transform>().First(t => t.name == name), "the furnished hall's");
        const System.Reflection.BindingFlags Any = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Instance;
        var catalog = (System.Array)typeof(GuildBootstrap).GetField("Catalog", Any).GetValue(null);
        int entry = System.Array.FindIndex(catalog.Cast<object>().ToArray(), c => (FurnitureType)c.GetType().GetField("Item1").GetValue(c) == FurnitureType.BossDesk);
        var placed = (GameObject)typeof(GuildBootstrap).GetMethod("Make", Any).Invoke(Game, new object[] { entry, new Vector3(3f, 0f, 3f), Quaternion.Euler(0f, 30f, 0f), 5 });
        Assert.IsTrue(GuildHall.BossSeat.transform.IsChildOf(placed.transform), "its own chair");
        Check(placed.transform, "a placed one's");
    }

    [UnityTest]
    public IEnumerator NothingFloatsWithoutASource()
    {
        yield return null;
        foreach (string name in new[] { "HallDustMotes", "HallWarmEmbers" }) Assert.IsNull(GameObject.Find(name), name);
    }
}
