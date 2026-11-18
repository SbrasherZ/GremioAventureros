using AdventurersGuild.Core;
using UnityEngine;

// The duel (V, and B with class skills): two adventurers fight each other with the enemies' AI (ArenaEnemy.Foe) while the
// player watches; nothing of theirs can touch the player, nor the player them. Repeating V or B starts another duel.
public sealed partial class ArenaBootstrap
{
    static readonly Vector3[] DuelStarts = { new Vector3(-2.5f, 0, 2.5f), new Vector3(2.5f, 0, 2.5f) };
    static readonly string[] DuelSides = { "del oeste", "del este" };

    public ArenaEnemy[] Duelists { get; private set; } // null outside a duel
    public ArenaEnemy DuelWinner { get; private set; }

    public void StartDuel(int? seed = null) => StartDuel(seed, skilled: false);
    public void StartSkilledDuel(int? seed = null) => StartDuel(seed, skilled: true);

    void StartDuel(int? seed, bool skilled)
    {
        DismissParty();
        Clear();
        var r = new System.Random(seed ?? rng.Next());
        var (a, b) = skilled ? DuelRules.RollSkilled(r) : DuelRules.Roll(r);
        var pair = new[] { a, b };
        Duelists = new ArenaEnemy[2];
        for (int i = 0; i < 2; i++)
        {
            var spec = new EnemySpec { Species = Species.Goblin, Weapon = DuelRules.Style(pair[i]), Duelist = pair[i], Seed = r.Next(1, int.MaxValue) };
            Duelists[i] = Spawn(spec, DuelStarts[i]);
            Duelists[i].Name = $"{DisplayText.Of(pair[i].Class)} {DuelSides[i]}";
            Duelists[i].Dueling = true;
        }
        Duelists[0].Foe = Duelists[1];
        Duelists[1].Foe = Duelists[0];
        string kind = skilled ? "Duelo con habilidades" : "Duelo";
        Banner($"{kind} · nivel {a.Stats.Level}: {Duelists[0].Name} contra {Duelists[1].Name}", 3);
        Note($"{kind}: {Duelists[0].Name} (pericia {a.Pericia}) contra {Duelists[1].Name} (pericia {b.Pericia}), nivel {a.Stats.Level}");
    }

    void DuelOver(ArenaEnemy loser)
    {
        if (DuelWinner || !loser.Foe) return; // both fell together: the first to fall lost
        DuelWinner = loser.Foe;
        string key = DuelWinner.Spec.Duelist is { Skilled: true } ? "B" : "V";
        Banner($"¡Gana {DuelWinner.Name}!  ({key}: otro duelo)", 5);
        Note($"{loser.Name} cae: gana {DuelWinner.Name} con {DuelWinner.Health:0}/{DuelWinner.MaxHealth:0} de vida");
    }

    // Top of the screen: each fighter's class, level, Pericia and health, side by side.
    void DuelHud(float w)
    {
        for (int i = 0; i < 2; i++)
        {
            var e = Duelists[i];
            if (!e) continue;
            var d = e.Spec.Duelist;
            var box = new Rect(w / 2 + (i == 0 ? -410 : 10), 8, 400, 22);
            GUI.Label(box, $"{e.Name} · nivel {d.Stats.Level} · pericia {d.Pericia}" + (e == DuelWinner ? " · ¡GANA!" : !e.Alive ? " · caído" : ""), centred);
            Bar(new Rect(box.x, 32, 400, 16), e.Health / e.MaxHealth, new Color(0.8f, 0.15f, 0.12f), $"VIDA {Mathf.Max(0, e.Health):0}/{e.MaxHealth:0}");
        }
    }
}
