using System.Collections;
using System.Collections.Generic;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Every standing pose keeps the feet as the footwear asks: flat in flat shoes, tipped only in heeled boots. The women's poses
// stood on their heels with the toes up (author, 2026-12-28).
public class StandingFeetTests
{
    const float Tolerance = 8f, PoseSeconds = 12f, Dt = 1f / 30f;

    [UnityTest, Timeout(300000)]
    public IEnumerator EveryStanceStandsAsItsFootwear()
    {
        Time.captureDeltaTime = Dt;
        var problems = new List<string>();
        try
        {
            foreach (var (piece, female) in new[] { ("uniforme_zapatos", true), ("uniforme_zapatos", false), ("placas", true) })
            {
                var figures = new List<(string stance, AdventurerFigure f)>();
                foreach (var stance in FigureClips.StancesFor(female))
                {
                    var root = new GameObject("Pies " + stance).transform;
                    root.position = new Vector3(figures.Count * 2f, 401f, 0f);
                    var look = new CharacterLook { Name = "Pies", Female = female, Values = new Dictionary<string, int>() };
                    var f = piece == "placas" ? PlateKnight(root)
                        : AdventurerFigure.CreatePlayer(root, Attire.Warrior, look, Color.white, Color.black, Color.blue, new[] { piece });
                    f.SetStance(stance);
                    figures.Add((stance, f));
                }
                float rest = Pitch(HumanBodyRest(female));
                for (float t = 0f; t < PoseSeconds; t += Dt)
                {
                    foreach (var (_, f) in figures) f.Tick(Dt, null, false);
                    yield return null;
                }
                foreach (var (stance, f) in figures)
                {
                    float want = f.Armour.Heel?.footDeg ?? 0f; // what the boots worn ask for
                    foreach (string side in new[] { "Left", "Right" })
                    {
                        float got = Pitch((f.Human.Bone(side + "Foot").position, f.Human.Bone(side + "Toes").position)) - rest;
                        if (Mathf.Abs(got - want) > Tolerance) problems.Add($"{piece} {(female ? "f" : "m")} {stance} {side}: {got:0} degrees toes-down, expected {want:0}");
                    }
                    Object.Destroy(f.transform.gameObject);
                }
                yield return null;
            }
        }
        finally { Time.captureDeltaTime = 0f; }
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    // A knight in the whole plate kit: the seed decides what she wears below.
    static AdventurerFigure PlateKnight(Transform root)
    {
        int seed = 1; // odd seeds are women
        while (HeavyArmour.LowerFor(seed, true) != HeavyArmour.Lower.Plate) seed += 2;
        return AdventurerFigure.CreateStaff(root, Attire.Knight, seed, "Caballera");
    }

    static float Pitch((Vector3 foot, Vector3 toes) bones)
    {
        var d = bones.toes - bones.foot;
        return Mathf.Atan2(-d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
    }

    // The bare body as modelled, before any pose.
    static (Vector3, Vector3) HumanBodyRest(bool female)
    {
        var go = new GameObject("Reposo");
        var f = AdventurerFigure.CreatePlayer(go.transform, Attire.Warrior, new CharacterLook { Name = "Reposo", Female = female, Values = new Dictionary<string, int>() },
            Color.white, Color.black, Color.blue, new[] { "uniforme_zapatos" });
        var bones = (f.Human.Bone("LeftFoot").position, f.Human.Bone("LeftToes").position);
        Object.Destroy(go);
        return bones;
    }
}
