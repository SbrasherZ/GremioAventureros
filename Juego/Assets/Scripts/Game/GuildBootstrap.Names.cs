using System.Collections;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// Who the player has met: nothing over someone's head before shaking hands, then their adventurer's name, and their real one once
// they trust the player (rules in Core/Guild.Names.cs). The handshake: from the card (E), F or its button.
public partial class GuildBootstrap
{
    const float HandshakeSeconds = 1.6f, HandshakeApproachSeconds = 1.2f; // s: the gesture; what they get to step closer
    const float HandshakeReach = 0.75f, HandshakeStep = 1.1f;             // m between the two when the hands meet; m/s of that step
    const float HandshakeStalled = 0.3f;                                  // m/s: coming closer slower than this, they stop there
    const float HandshakeHeight = 0.18f, HandshakeShake = 0.035f;         // m over the NPC's root (1 m over the floor); m up and down
    const float HandshakeLook = 26f, HandshakeLookSpeed = 60f;            // degrees down the eyes go to the hands, and per second
    const float HandshakePumps = 2.5f;                                    // ups and downs while the hands are together
    const float NameBubbleSeconds = 4f;

    static readonly string[] MetLines =
    {
        "Un gusto. Acá me dicen {0}.", "{0}, para servir al gremio.", "Buen apretón. Soy {0}.", "Me conocen como {0}. Ahora tú también.", "{0}. Y si te dijeron otra cosa de mí, es mentira.",
    };
    static readonly string[] RealNameLines =
    {
        "Entre nosotros: me llamo {0}.", "Te ganaste saberlo. Mi nombre es {0}.", "Antes de ser {1} me llamaban {0}. Que quede aquí.",
    };
    static readonly string[] RefusedHandLines = { "No tengo nada que estrecharte.", "Guárdate la mano.", "Contigo, ni el saludo." };

    Coroutine handshake;

    // Someone with no name yet, by what can be seen: "Una guerrera".
    static string Stranger(Adventurer a)
    {
        string article = DisplayText.Gendered(a, "Un", "Una");
        return a.ClassPending ? article + DisplayText.Gendered(a, " recién llegado", " recién llegada") : $"{article} {ClassWord(a)}";
    }

    // How the player calls someone met in the world: what they know of them.
    static string SeenName(Adventurer a) =>
        a.WorldName is not string shown ? Stranger(a) : a.RealNameKnown ? $"{shown} ({a.RealName})" : shown;

    bool CanShakeHands(AdventurerNpc npc) => npc && npc.Data != null && !npc.PlayerAvatar && !npc.Data.Met;

    // F with someone's card open. True when the key was used.
    bool HandshakeKey(Keyboard keyboard)
    {
        if (building || playerInviteOpen || !keyboard.fKey.wasPressedThisFrame || !CanShakeHands(inspectedNpc)) return false;
        ShakeHandsWith(inspectedNpc);
        return true;
    }

    public Handshake ShakeHandsWith(AdventurerNpc npc)
    {
        var a = npc.Data;
        var result = guild.ShakeHands(a);
        if (result == Handshake.Refused)
        {
            ShowBubble(npc, RefusedHandLines[rng.Next(RefusedHandLines.Length)]);
            ShowFloatingNote($"{SeenName(a)} no quiere darte la mano");
            return result;
        }
        if (result == Handshake.AlreadyMet) return result;
        ShowBubble(npc, string.Format(MetLines[rng.Next(MetLines.Length)], a.ShownName), NameBubbleSeconds);
        Log($"{(AdventurerMode ? guild.PlayerAdventurer.ShownName : "El Jefe")} y {a.ShownName} se estrechan la mano", LogTab.Social, a);
        OnNameLearned(a);
        if (handshake != null) { StopCoroutine(handshake); EndHandshake(); } // the hand it was holding is let go first
        shakingWith = npc;
        handshake = StartCoroutine(HandshakeGesture(npc));
        Save();
        return result;
    }

    // They have known each other long enough: told when the player stops to look at them.
    void HearRealName(AdventurerNpc npc)
    {
        if (!npc || !guild.LearnRealName(npc.Data)) return;
        var a = npc.Data;
        ShowBubble(npc, string.Format(RealNameLines[rng.Next(RealNameLines.Length)], a.RealName, a.ShownName), NameBubbleSeconds);
        ShowFloatingNote($"{a.ShownName} te dijo su nombre real: {a.RealName}");
        OnNameLearned(a);
        Save();
    }

    // The house they live in can now carry their name.
    void OnNameLearned(Adventurer a)
    {
        if (guild.HomeOf(a) is Home home && houses.ContainsKey(home)) RebuildHouse(home, houseDoors.TryGetValue(home, out var door) && door.TargetOpen);
    }

    IEnumerator HandshakeGesture(AdventurerNpc npc)
    {
        npc.HoldFor(HandshakeApproachSeconds + HandshakeSeconds);
        float last = float.MaxValue;
        for (float t = 0; t < HandshakeApproachSeconds && npc; t += Time.deltaTime)
        {
            npc.LookAtForHandshake(PlayerPosition);
            float apart = Vector3.Distance(PlayerPosition, npc.transform.position);
            if (last - apart < HandshakeStalled * Time.deltaTime) break; // there, or the crowd lets them come no closer
            last = apart;
            if (!npc.StepToward(PlayerPosition, HandshakeReach, HandshakeStep * Time.deltaTime)) break;
            yield return null;
        }
        for (float t = 0; t < HandshakeSeconds && npc; t += Time.deltaTime)
        {
            float k = t / HandshakeSeconds;
            float weight = Mathf.SmoothStep(0, 1, Mathf.Min(k, 1 - k) * 4f);
            Vector3 at = Vector3.Lerp(PlayerPosition, npc.transform.position, 0.5f);
            at.y = npc.transform.position.y + HandshakeHeight + HandshakeShake * Mathf.Sin(k * HandshakePumps * 2 * Mathf.PI) * weight;
            npc.LookAtForHandshake(PlayerPosition);
            npc.Figure.HandTo(at, weight);
            if (!thirdPerson && pitch < HandshakeLook) pitch = Mathf.MoveTowards(pitch, HandshakeLook, HandshakeLookSpeed * Time.deltaTime); // the hands come into view
            if (playerFigure) playerFigure.HandTo(at, weight);
            yield return null;
        }
        EndHandshake();
    }

    AdventurerNpc shakingWith;

    void EndHandshake()
    {
        if (shakingWith) { shakingWith.Figure.HandTo(null, 0); shakingWith.LookAtForHandshake(null); }
        if (playerFigure) playerFigure.HandTo(null, 0);
        shakingWith = null;
        handshake = null;
    }
}
