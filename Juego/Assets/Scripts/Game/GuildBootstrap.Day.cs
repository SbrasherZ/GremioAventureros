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

    static string GatherName(string resourceId) => resourceId == Guild.WoodId ? "Recolectar madera" : "Recolectar piedra";
    static string ForestTripName(string resourceId) => resourceId == Guild.WoodId ? "Ir al bosque por madera" : "Ir al bosque por piedra";

    int bloodMoonWarnedDay, bloodMoonStartedDay;
    Weather? lastWeather;

    void AdvanceDay(float seconds, Mission keep = null)
    {
        var dawn = guild.Advance(seconds, rng, ContractName, keep ?? (party.Count > 0 ? partyMission : PreparedOuting?.Mission), GatherName);
        if (guild.Capacity > lastCapacity) { SummonUpToCapacity(); RefreshTown(); } // the newcomer gets its tent pitch at once, not at the next town check
        if (dawn != null)
        {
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
            if (dawn.ShopkeeperWage > 0) line += $" · jornal del tendero: {Currency.Format(dawn.ShopkeeperWage)}";
            if (dawn.ShopkeeperQuit) line += " · el tendero se fue: la caja no alcanzaba para su jornal";
            if (dawn.MerchantUnits > 0) line += $" · el mercader ambulante les compró a los aventureros {dawn.MerchantUnits} recursos por {Currency.Format(dawn.MerchantPaid)}";
            if (dawn.Crafted > 0) line += $" · las tiendas fabricaron {dawn.Crafted} productos";
            if (dawn.Recycled > 0) line += $" · la herrería fundió {dawn.Recycled} {(dawn.Recycled == 1 ? "arma" : "armas")}";
            if (dawn.Rent > 0) line += $" · alquiler de las tiendas: {Currency.Format(dawn.Rent)}";
            Log(line);
            if (dawn.OrderFilled != null)
                Log($"Pedido de la Corona cumplido (+{Guild.CrownOrderReputation} de reputación)");
            if (dawn.OrderExpired != null)
                Log("El pedido de la Corona venció");
            if (dawn.OrderStarted != null && guild.ActiveCrownOrder is PriceEvent order)
            {
                string units = guild.Story.FindResource(dawn.OrderStarted)?.Units ?? dawn.OrderStarted;
                string mult = order.Multiplier.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',');
                Log($"La Corona pide {order.Wanted} {units} en {order.EndDay - dawn.Day} días: se pagan ×{mult}");
            }
            if (dawn.NewSeason && dawn.Day > 1) Log($"Empieza {DisplayText.Of(guild.Season)} del año {guild.Year}");
            LogBuilt();
            if (dawn.ReceptionistQuit) ForgetReview();
            if (receptionist) receptionist.Show(guild.ReceptionistHired);
            Save();
        }
        else if (guild.BuiltPending.Count > 0)
        {
            LogBuilt();
            Save();
        }
        if (guild.BloodMoonToday)
        {
            if (bloodMoonWarnedDay != guild.Day && guild.DayTime >= Guild.TimeAt(CalendarRules.BloodMoonWarnHour))
            {
                bloodMoonWarnedDay = guild.Day;
                Log("La luna sale roja esta noche: las mazmorras serán más duras y pagarán más");
            }
            if (bloodMoonStartedDay != guild.Day && guild.IsBloodMoon)
            {
                bloodMoonStartedDay = guild.Day;
                Log("Sale la Luna de Sangre");
            }
        }
        Weather now = guild.Weather;
        if (lastWeather != now)
        {
            if (now == Weather.DarkClouds) Log("Se juntan nubes negras: puede llover");
            else if (now == Weather.Rain) Log("Empieza a llover");
            else if (now == Weather.Storm) Log("Se larga una tormenta");
            else if (lastWeather == Weather.Rain || lastWeather == Weather.Storm) Log("Deja de llover");
            else if (dawn == null && lastWeather == Weather.DarkClouds) Log("Las nubes negras se van sin llover");
            lastWeather = now;
        }
    }

    string CalendarLine() =>
        $"Día {guild.DayOfMonth} de {DisplayText.Of(guild.Season)}, año {guild.Year} · {DisplayText.Weekday(guild.Weekday)} · {Clock(guild.Hour)} ({PhaseNames[(int)guild.Phase]}) · {DisplayText.Of(guild.Weather)}"
        + (guild.IsBloodMoon ? " <color=#ff4d4d>· Luna de Sangre</color>" : "");

    static string Clock(double hour) => $"{(int)hour:00}:{(int)(hour * 60) % 60:00}"; // "14:05"

    // ---------- The receptionist ----------

    const int ReceptionistSeed = 1777;
    AdventurerFigure receptionist;
    bool reviewed;     // she has looked at the closed request
    string heldReason; // why she holds it for the Boss; null when she is not holding it

    void CreateReceptionist()
    {
        var go = new GameObject("Recepcionista");
        go.transform.position = GuildHall.ReceptionistSpot;
        receptionist = AdventurerFigure.CreateStaff(go.transform, Attire.Receptionist, ReceptionistSeed, "Recepcionista");
        receptionist.FaceNow(180);
        receptionist.Show(guild.ReceptionistHired);
    }

    void TickReceptionist()
    {
        // She looks at the Boss when he comes to the front of the counter, and out over the hall otherwise.
        var p = player.transform.position;
        var spot = GuildHall.ReceptionistSpot;
        var face = AtCounter && p.z < GuildHall.Counter.z ? p : new Vector3(spot.x, 1, GuildHall.CurrentPlan.Reception.Rect.ZMin);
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
        if (keyboard.jKey.wasPressedThisFrame) ToggleReceptionist();
    }

    void ToggleReceptionist()
    {
        guild.ReceptionistDismissed = !guild.ReceptionistDismissed;
        Log(guild.ReceptionistHired ? $"La recepcionista vuelve al mostrador (jornal de {Currency.Format(Guild.ReceptionistWage)} al amanecer)"
            : "Despediste a la recepcionista: las solicitudes esperan al Jefe");
        if (receptionist) receptionist.Show(guild.ReceptionistHired);
        ForgetReview();
        Save();
    }

    void ToggleShopkeeper()
    {
        if (guild.ShopkeeperHired)
        {
            guild.DismissShopkeeper();
            Log("Despediste al tendero: la tienda solo abre cuando estás en el mostrador", LogTab.Sales);
        }
        else if (guild.HireShopkeeper())
        {
            Log($"Contrataste un tendero (jornal de {Currency.Format(Guild.ShopkeeperWage)} al amanecer)", LogTab.Sales);
        }
        Save();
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

    const float WinterSunElevScale = 0.75f, SummerSunElevScale = 1.1f;
    const float MoonLightElevation = 35f, MoonFullIntensity = 0.3f, MoonNewIntensity = 0.15f;
    const float CloudSunDimStart = 0.4f, CloudSunDimMax = 0.55f;
    const float RainAmbientDimMax = 0.3f, RainFogEndShrinkMax = 0.45f;
    const float LightningSunBoost = RainFx.LightningSunBoost;
    static readonly Color MoonLightColor = new Color(0.62f, 0.70f, 1f);
    static readonly Color BloodMoonLightColor = new Color(1f, 0.40f, 0.35f);
    static readonly Color RainFogGrey = new Color(0.55f, 0.58f, 0.62f);

    // Over the day (by the clock, from dawn at 06:00 to the next): sun elevation in degrees, sun intensity (the scene's own is 2),
    // sun colour, ambient tint, and how bright the hall's lamps are against their own setting.
    static float At(float hour) => (hour - Guild.DawnHour + 24) % 24 / 24; // share of the day since dawn
    static readonly (float at, float elevation, float intensity, Color sun, Color ambient, float lamps)[] Sky =
    {
        (0, 8, 0.8f, new Color(1f, 0.72f, 0.52f), new Color(0.75f, 0.66f, 0.62f), 1.3f),
        (At(7.5f), 24, 1.4f, new Color(1f, 0.9f, 0.78f), new Color(0.92f, 0.88f, 0.85f), 1.1f),
        (At(10), 45, 2f, Color.white, Color.white, 1f),
        (At(15), 50, 2f, Color.white, Color.white, 1f),
        (At(17.5f), 32, 1.6f, new Color(1f, 0.86f, 0.7f), new Color(0.9f, 0.82f, 0.76f), 1.15f),
        (At(19.5f), 10, 0.9f, new Color(1f, 0.56f, 0.32f), new Color(0.7f, 0.56f, 0.5f), 1.4f),
        (At(20.5f), -4, 0.25f, new Color(0.8f, 0.45f, 0.4f), new Color(0.48f, 0.45f, 0.58f), 1.7f),
        (At(23), -18, 0.08f, new Color(0.5f, 0.6f, 1f), new Color(0.36f, 0.40f, 0.58f), 1.85f),
        (At(4), -10, 0.12f, new Color(0.6f, 0.6f, 0.9f), new Color(0.42f, 0.43f, 0.58f), 1.75f),
        (1, 8, 0.8f, new Color(1f, 0.72f, 0.52f), new Color(0.75f, 0.66f, 0.62f), 1.3f),
    };
    // The scene's untouched ambient and fog, taken once per play session: the scene's settings may outlive a reload.
    static bool skyTaken;
    static SphericalHarmonicsL2 ambientBase;
    static Color fogBase;
    SkyPainter skyPainter;
    RainFx rainFx;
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
        skyPainter ??= new SkyPainter();
        rainFx ??= RainFx.Create(transform);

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

        float seasonElev = guild.Season == Season.Winter ? WinterSunElevScale
            : guild.Season == Season.Summer ? SummerSunElevScale : 1f;
        float sunElevation = Mathf.Lerp(a.elevation, b.elevation, t) * seasonElev;
        Quaternion sunRot = Quaternion.Euler(sunElevation, sunYaw, 0);
        Vector3 sunDir = -(sunRot * Vector3.forward);

        int daySeed = SaveFormat.StableHash($"{guild.Seed}/{guild.Day}");
        float cover = Mathf.Clamp01((float)guild.CloudCover);
        float rain = Mathf.Clamp01((float)guild.RainStrength);
        Weather weather = guild.Weather;
        bool darkClouds = weather == Weather.DarkClouds || weather == Weather.Rain || weather == Weather.Storm;
        bool bloodMoon = guild.BloodMoonToday;
        float moonPhase = bloodMoon
            ? 0.5f
            : (guild.DayOfMonth % CalendarRules.DaysPerMonth) / (float)CalendarRules.DaysPerMonth;

        skyPainter.Paint(sunDir, f, guild.Season, daySeed, cover, rain, darkClouds, bloodMoon, moonPhase);

        var viewCam = cam ? cam : Camera.main ? Camera.main.transform : null;
        bool sheltered = viewCam && GuildHall.IsInBuilding(viewCam.position);
        rainFx.Set(rain, weather == Weather.Storm, sheltered);
        float flash = rainFx.FlashIntensity;

        float cloudDim = 1f - CloudSunDimMax * Mathf.Max(0f, cover - CloudSunDimStart) / (1f - CloudSunDimStart);
        float sunWeight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-2f, 6f, sunElevation));
        float moonWeight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-2f, -10f, sunElevation));
        if (moonWeight > 0f)
        {
            float moonFullness = 1f - Mathf.Abs(moonPhase - 0.5f) * 2f;
            float moonIntensity = sunBase * Mathf.Lerp(MoonNewIntensity, MoonFullIntensity, moonFullness);
            sun.transform.rotation = Quaternion.Euler(MoonLightElevation, sunYaw + 180f, 0);
            sun.intensity = moonIntensity * moonWeight * cloudDim + flash * LightningSunBoost;
            sun.color = Color.Lerp(bloodMoon ? BloodMoonLightColor : MoonLightColor, RainFx.LightningColor, flash);
        }
        else
        {
            sun.transform.rotation = sunRot;
            sun.intensity = sunBase * Mathf.Lerp(a.intensity, b.intensity, t) / 2 * sunWeight * cloudDim + flash * LightningSunBoost;
            sun.color = Color.Lerp(Color.Lerp(a.sun, b.sun, t), RainFx.LightningColor, flash);
        }

        var tint = Color.Lerp(a.ambient, b.ambient, t);
        var ambientTint = tint * (1f - RainAmbientDimMax * rain);
        var probe = ambientBase;
        for (int k = 0; k < 9; k++)
        {
            probe[0, k] *= ambientTint.r;
            probe[1, k] *= ambientTint.g;
            probe[2, k] *= ambientTint.b;
        }
        RenderSettings.ambientProbe = probe;
        Color fogCol = fogBase * tint;
        RenderSettings.fogColor = Color.Lerp(fogCol, RainFogGrey * tint, rain);
        RenderSettings.fogEndDistance = Territory.FogEnd * (1f - RainFogEndShrinkMax * rain); // Territory sets the town fog in its Start
        float lamp = Mathf.Lerp(a.lamps, b.lamps, t);
        foreach (var pair in lamps) if (pair.Key) pair.Key.intensity = pair.Value * lamp;
    }
}
