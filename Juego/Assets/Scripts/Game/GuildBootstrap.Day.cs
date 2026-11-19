using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

// The guild's day: the clock and the Crown's contracts each morning (rules in Guild.Day.cs), the light of each phase, and the
// receptionist who answers party requests while the Boss is away from the counter. H changes her policy, J dismisses or
// rehires her.
public partial class GuildBootstrap
{
    static readonly string[] PhaseNames = { "mañana", "día", "tarde", "noche" }; // DayPhase order
    static readonly string[] PolicyNames = { "prudente", "confiada", "solo el Jefe" }; // ReceptionPolicy order
    static readonly string[] PolicyRules =
    {
        "aprueba si estima dificultad baja o media y nadie está por debajo del rango de la mazmorra",
        "aprueba salvo que estime dificultad alta y alguien esté por debajo del rango",
        "no aprueba nada: guarda cada solicitud para el Jefe",
    };

    // Display names of the contracts (saved with them). The old endless board used the same ones.
    static string ContractName(Rank tier, bool dungeon, bool night = false) => night
        ? (dungeon ? $"Mazmorra nocturna de rango {tier}" : $"Cacería nocturna de rango {tier}")
        : dungeon ? $"Limpiar mazmorra de rango {tier}" : $"Encargo de rango {tier}";

    void AdvanceDay(float seconds, Mission keep = null)
    {
        var dawn = guild.Advance(seconds, rng, ContractName, keep ?? (party.Count > 0 ? partyMission : PreparedOuting?.Mission));
        if (dawn == null) return;
        if (PreparedOuting != null && (!guild.Board.Contains(PreparedOuting.Mission) || !guild.Available(PreparedOuting.Mission)))
        {
            ReleasePreparedEscorts();
            PreparedOuting = null;
            Log("La misión preparada cerró al amanecer");
        }
        int dungeons = dawn.Posted.Count(m => m.IsDungeon), night = dawn.Posted.Count(m => m.Night);
        string line = $"Amanece el día {dawn.Day}: la Corona trae {dawn.Posted.Count} contratos ({dawn.Posted.Count - dungeons} encargos, {dungeons} mazmorras; {night} nocturnos)";
        if (dawn.Expired > 0) line += $" · vencieron {dawn.Expired} sin cumplir ({dawn.Reputation} de reputación)";
        if (dawn.Wage > 0) line += $" · jornal de la recepcionista: {Currency.Format(dawn.Wage)}";
        if (dawn.ReceptionistQuit) line += " · la recepcionista se fue: la caja no alcanzaba para su jornal";
        if (dawn.MerchantUnits > 0) line += $" · el mercader ambulante les compró a los aventureros {dawn.MerchantUnits} recursos por {Currency.Format(dawn.MerchantPaid)}";
        Log(line);
        LogBuilt(dawn);
        if (dawn.ReceptionistQuit) ForgetReview();
        if (receptionist) receptionist.Show(guild.ReceptionistHired);
        Save();
    }

    static string Clock(double hour) => $"{(int)hour:00}:{(int)(hour * 60) % 60:00}"; // "14:05"

    // ---------- The receptionist ----------

    static readonly Vector3 ReceptionistSpot = new Vector3(-1.1f, 1, 7.95f); // behind the counter, beside the Boss's place
    const int ReceptionistSeed = 1777;
    AdventurerFigure receptionist;
    bool reviewed;     // she has looked at the closed request
    string heldReason; // why she holds it for the Boss; null when she is not holding it

    void CreateReceptionist()
    {
        var go = new GameObject("Recepcionista");
        go.transform.position = ReceptionistSpot;
        receptionist = AdventurerFigure.CreateStaff(go.transform, Attire.Receptionist, ReceptionistSeed, "Recepcionista");
        receptionist.FaceNow(180);
        receptionist.Show(guild.ReceptionistHired);
    }

    void TickReceptionist()
    {
        // She looks at the Boss when he comes to the front of the counter, and out over the hall otherwise.
        var p = player.transform.position;
        var face = AtCounter && p.z < GuildHall.Counter.z ? p : new Vector3(ReceptionistSpot.x, 1, 0);
        receptionist.Tick(Time.deltaTime, face, false);
    }

    void ReceptionKeys(Keyboard keyboard)
    {
        if (keyboard.hKey.wasPressedThisFrame)
        {
            guild.Policy = (ReceptionPolicy)(((int)guild.Policy + 1) % PolicyNames.Length);
            Log($"Política de la recepcionista: {PolicyNames[(int)guild.Policy]} ({PolicyRules[(int)guild.Policy]})");
            ForgetReview(); // a request she is holding is looked at again under the new policy
            Save();
        }
        if (keyboard.jKey.wasPressedThisFrame)
        {
            guild.ReceptionistDismissed = !guild.ReceptionistDismissed;
            Log(guild.ReceptionistHired ? $"La recepcionista vuelve al mostrador (jornal de {Currency.Format(Guild.ReceptionistWage)} al amanecer)"
                : "Despediste a la recepcionista: las solicitudes esperan al Jefe");
            receptionist.Show(guild.ReceptionistHired);
            ForgetReview();
            Save();
        }
    }

    void ForgetReview()
    {
        reviewed = false;
        heldReason = null;
    }

    // A closed request with the Boss away: she approves it under her policy, or holds it for him with her reasons.
    void Review()
    {
        reviewed = true;
        var verdict = guild.Review(party.ConvertAll(n => n.Data), partyMission, partyEstimate);
        string why = guild.Policy == ReceptionPolicy.BossOnly ? "su orden es dejarle todo al Jefe"
            : $"estima dificultad {DisplayText.Difficulty(partyEstimate)}; "
              + (verdict.Below != null ? $"{verdict.Below.Name} está por debajo del rango {partyMission.Rank}" : $"todos son de rango {partyMission.Rank} o más");
        receptionist.Gesture();
        if (verdict.Approve)
        {
            Log($"Recepcionista ({PolicyNames[(int)guild.Policy]}): aprueba el grupo de {party.Count} a {partyMission.Name} — {why}");
            Approve(false);
        }
        else
        {
            heldReason = why;
            Log($"Recepcionista ({PolicyNames[(int)guild.Policy]}): guarda la solicitud para el Jefe — {why}");
        }
    }

    // The request ran out of time while she held it: she turns it down, saying why.
    void ReceptionistRejects()
    {
        Log($"Recepcionista ({PolicyNames[(int)guild.Policy]}): rechaza el grupo de {party.Count} a {partyMission.Name} — {heldReason}; el Jefe no vino");
        receptionist.Gesture();
        DisbandParty("la recepcionista lo rechazó al vencer el plazo", refused: true);
    }

    // ---------- Light ----------

    // Over the day (by the clock, from dawn at 06:00 to the next): sun elevation in degrees, sun intensity (the scene's own is 2),
    // sun colour, ambient tint, and how bright the hall's lamps are against their own setting. Below the horizon the sky goes dark.
    static float At(float hour) => (hour - Guild.DawnHour + 24) % 24 / 24; // share of the day since dawn
    static readonly (float at, float elevation, float intensity, Color sun, Color ambient, float lamps)[] Sky =
    {
        (0, 8, 0.8f, new Color(1f, 0.72f, 0.52f), new Color(0.75f, 0.66f, 0.62f), 1.3f),
        (At(7.5f), 24, 1.4f, new Color(1f, 0.9f, 0.78f), new Color(0.92f, 0.88f, 0.85f), 1.1f),
        (At(10), 45, 2f, Color.white, Color.white, 1f),
        (At(15), 50, 2f, Color.white, Color.white, 1f),
        (At(17.5f), 32, 1.6f, new Color(1f, 0.86f, 0.7f), new Color(0.9f, 0.82f, 0.76f), 1.15f),
        (At(19.5f), 10, 0.9f, new Color(1f, 0.56f, 0.32f), new Color(0.7f, 0.56f, 0.5f), 1.4f),
        (At(20.5f), -4, 0.25f, new Color(0.8f, 0.45f, 0.4f), new Color(0.4f, 0.37f, 0.48f), 1.7f),
        (At(23), -18, 0.08f, new Color(0.5f, 0.6f, 1f), new Color(0.24f, 0.27f, 0.42f), 1.85f),
        (At(4), -10, 0.12f, new Color(0.6f, 0.6f, 0.9f), new Color(0.3f, 0.3f, 0.45f), 1.75f),
        (1, 8, 0.8f, new Color(1f, 0.72f, 0.52f), new Color(0.75f, 0.66f, 0.62f), 1.3f),
    };
    // The scene's untouched ambient and fog, taken once per play session: the scene's settings may outlive a reload.
    static bool skyTaken;
    static SphericalHarmonicsL2 ambientBase;
    static Color fogBase;
    Light sun;
    float sunYaw, sunBase = 2, nextLampScan;
    readonly Dictionary<Light, float> lamps = new Dictionary<Light, float>();

    void UpdateLight()
    {
        if (!skyTaken)
        {
            skyTaken = true;
            ambientBase = RenderSettings.ambientProbe;
            fogBase = RenderSettings.fogColor;
        }
        if (!sun)
        {
            sun = FindObjectsByType<Light>().FirstOrDefault(l => l.type == LightType.Directional);
            if (!sun) return;
            sunYaw = sun.transform.eulerAngles.y;
            sunBase = sun.intensity;
        }
        if (Time.unscaledTime >= nextLampScan) // new pieces bring their own lamps; removed ones take theirs
        {
            nextLampScan = Time.unscaledTime + 2;
            foreach (var l in FindObjectsByType<Light>())
                if (l.type != LightType.Directional && !lamps.ContainsKey(l)) lamps[l] = l.intensity;
            foreach (var gone in lamps.Keys.Where(l => !l).ToList()) lamps.Remove(gone);
        }

        float f = (float)guild.DayFraction;
        int i = 1;
        while (i < Sky.Length - 1 && f > Sky[i].at) i++;
        var (a, b) = (Sky[i - 1], Sky[i]);
        float t = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a.at, b.at, f));
        sun.transform.rotation = Quaternion.Euler(Mathf.Lerp(a.elevation, b.elevation, t), sunYaw, 0);
        sun.intensity = sunBase * Mathf.Lerp(a.intensity, b.intensity, t) / 2;
        sun.color = Color.Lerp(a.sun, b.sun, t);
        var tint = Color.Lerp(a.ambient, b.ambient, t);
        var probe = ambientBase;
        for (int k = 0; k < 9; k++)
        {
            probe[0, k] *= tint.r;
            probe[1, k] *= tint.g;
            probe[2, k] *= tint.b;
        }
        RenderSettings.ambientProbe = probe;
        RenderSettings.fogColor = fogBase * tint;
        float lamp = Mathf.Lerp(a.lamps, b.lamps, t);
        foreach (var pair in lamps) if (pair.Key) pair.Key.intensity = pair.Value * lamp;
    }
}
