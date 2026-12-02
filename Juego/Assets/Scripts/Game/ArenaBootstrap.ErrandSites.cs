using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// Scene integration and interaction loop for Herd, Free, Repair, and Track errand sites in forest and meadow outings.
public sealed partial class ArenaBootstrap
{
    const string SiteBarId = "player.site";
    const string NeedRepairMaterialLine = "Necesitás un tronco de madera para reparar esta cerca";
    const string AlertFreeLine = "En alerta: no podés liberar";
    const string AlertRepairLine = "En alerta: no podés reparar";
    const string AlertTrackLine = "En alerta: no podés examinar";

    public static void LoadOutingForTest(string title) => SceneSwitch.Load(SceneName, Boot, title, "Preparando el encargo…");

    public bool IsInteractingWithSite => activeSiteIndex >= 0;
    public float SiteHoldProgress => activeSiteIndex >= 0 && siteHoldDuration > 0f ? Mathf.Clamp01(siteHoldTime / siteHoldDuration) : 0f;
    public float SiteHoldRemainingSeconds => activeSiteIndex >= 0 ? Mathf.Max(0f, siteHoldDuration - siteHoldTime) : 0f;
    public ErrandSiteVisuals ForestSiteVisualsForTest => forestSiteVisuals;

    ErrandSiteVisuals forestSiteVisuals;
    int activeSiteIndex = -1;
    Vector3 siteHoldStartPos;
    float siteHoldTime;
    float siteHoldDuration;
    bool siteNeedsRelease;
    int pennedSheepVisualCount;

    void ClearErrandSitesState()
    {
        forestSiteVisuals = null;
        activeSiteIndex = -1;
        siteHoldTime = 0f;
        siteHoldDuration = 0f;
        siteNeedsRelease = false;
        pennedSheepVisualCount = 0;
    }

    void InitErrandSites()
    {
        forestSiteVisuals = forestRoot ? forestRoot.GetComponentInChildren<ErrandSiteVisuals>(true) : null;
        pennedSheepVisualCount = 0;
        if (forestSiteVisuals != null)
            forestSiteVisuals.BindRuntime(Player ? Player.transform : null, forestEntranceWorld, OnSheepPennedFromScene);
    }

    Vector3 OnSheepPennedFromScene(int siteIndex)
    {
        Vector3 spot = forestSiteVisuals != null
            ? forestSiteVisuals.CorralSpotForSlot(pennedSheepVisualCount)
            : Vector3.zero;
        if (ForestRun != null && ForestRun.PenSheep(siteIndex))
        {
            pennedSheepVisualCount++;
            GameAudio.Play(Snd.Pickup);
            Note("Oveja en el corral");
            if (forestSiteVisuals != null)
                Floating(forestSiteVisuals.PenWorldCenter + Vector3.up * 0.9f, "¡Al corral!", ForestGameTuning.PickupBarColor);
        }
        return spot;
    }

    bool IsSiteInteractable(int siteIndex)
    {
        if (ForestRun?.Sites == null || siteIndex < 0 || siteIndex >= ForestRun.Sites.Count) return false;
        var site = ForestRun.Sites[siteIndex];
        if (site.Done) return false;
        return site.Kind switch
        {
            ErrandGoalKind.Free => true,
            ErrandGoalKind.Repair => true,
            ErrandGoalKind.Track => site.Order == ForestRun.NextClue,
            _ => false,
        };
    }

    int NearestForestSite(out float bestDist)
    {
        bestDist = ForestGameTuning.PickupInteractRange;
        if (ForestRun?.Sites == null || Cave == null || !Player) return -1;
        int best = -1;
        Vector3 p = Player.transform.position;
        var sites = ForestRun.Sites;
        for (int i = 0; i < sites.Count; i++)
        {
            if (!IsSiteInteractable(i)) continue;
            var (wx, wz) = Cave.CellToWorld(sites[i].Position.X, sites[i].Position.Z);
            float d = FlatDistance(p, new Vector3(wx, 0f, wz));
            if (d <= bestDist)
            {
                bestDist = d;
                best = i;
            }
        }
        return best;
    }

    void NearestForestInteractable(out int pickupIndex, out int siteIndex)
    {
        pickupIndex = NearestForestPickup();
        siteIndex = NearestForestSite(out float siteDist);
        if (pickupIndex < 0 || siteIndex < 0 || !Player || Cave == null) return;

        var pk = ForestRun.Pickups[pickupIndex];
        var (px, pz) = Cave.CellToWorld(pk.Position.X, pk.Position.Z);
        float pickupDist = FlatDistance(Player.transform.position, new Vector3(px, 0f, pz));
        if (pickupDist <= siteDist) siteIndex = -1;
        else pickupIndex = -1;
    }

    void UpdateForestSiteHold(Keyboard k, int nearSite)
    {
        if (!k.eKey.isPressed)
        {
            if (activeSiteIndex >= 0) CancelForestSiteHold();
            return;
        }
        if (siteNeedsRelease) return;
        if (Player.Current != ArenaPlayer.Action.Idle || Player.Cast != null)
        {
            CancelForestSiteHold(requireRelease: true);
            return;
        }

        if (InForestCombatAlert)
        {
            int idx = activeSiteIndex >= 0 ? activeSiteIndex : nearSite;
            CancelForestSiteHold(requireRelease: true);
            if (idx >= 0 && idx < ForestRun.Sites.Count)
            {
                string line = AlertLineForSite(ForestRun.Sites[idx].Kind);
                Note(line);
                Floating(Player.transform.position + Player.Forward * 1.1f + Vector3.up * 0.4f, line, UiTheme.WarningColor);
            }
            return;
        }

        if (activeSiteIndex < 0)
        {
            if (nearSite < 0) return;
            var cand = ForestRun.Sites[nearSite];
            if (cand.Kind == ErrandGoalKind.Repair && !ForestRun.CanRepair(nearSite))
            {
                if (k.eKey.wasPressedThisFrame)
                {
                    Note(NeedRepairMaterialLine);
                    Floating(Player.transform.position + Player.Forward * 1.1f + Vector3.up * 0.4f, NeedRepairMaterialLine, UiTheme.WarningColor);
                }
                siteNeedsRelease = true;
                return;
            }

            activeSiteIndex = nearSite;
            siteHoldStartPos = Player.transform.position;
            siteHoldTime = 0f;
            siteHoldDuration = HoldSecondsForSite(cand.Kind);
        }

        if (!IsSiteInteractable(activeSiteIndex))
        {
            CancelForestSiteHold();
            return;
        }

        var site = ForestRun.Sites[activeSiteIndex];
        if (site.Kind == ErrandGoalKind.Repair && !ForestRun.CanRepair(activeSiteIndex))
        {
            CancelForestSiteHold(requireRelease: true);
            Note(NeedRepairMaterialLine);
            return;
        }

        var (wx, wz) = Cave.CellToWorld(site.Position.X, site.Position.Z);
        if (FlatDistance(Player.transform.position, siteHoldStartPos) > ForestGameTuning.PickupCancelMoveDistance
            || FlatDistance(Player.transform.position, new Vector3(wx, 0f, wz)) > ForestGameTuning.PickupInteractRange)
        {
            CancelForestSiteHold(requireRelease: true);
            return;
        }

        siteHoldTime += Time.deltaTime;
        if (siteHoldTime >= siteHoldDuration)
            CompleteForestSite(activeSiteIndex);
    }

    public void CancelForestSiteHold(bool requireRelease = false)
    {
        activeSiteIndex = -1;
        siteHoldTime = 0f;
        siteHoldDuration = 0f;
        if (requireRelease) siteNeedsRelease = true;
    }

    bool CompleteForestSite(int siteIndex)
    {
        if (!InForestOuting || ForestRun?.Sites == null || Cave == null) return false;
        if (siteIndex < 0 || siteIndex >= ForestRun.Sites.Count) return false;
        var site = ForestRun.Sites[siteIndex];
        var (wx, wz) = Cave.CellToWorld(site.Position.X, site.Position.Z);
        Vector3 siteWorld = OnGround(wx, wz);

        switch (site.Kind)
        {
            case ErrandGoalKind.Free:
            {
                if (!ForestRun.Free(siteIndex)) return false;
                GameAudio.Play(Snd.Pickup);
                string thanks = forestSiteVisuals != null
                    ? forestSiteVisuals.ReleaseCaptive(siteIndex)
                    : ErrandSiteTuning.FreeThankLines[0];
                Floating(siteWorld + Vector3.up * 1.1f, "¡Libre!", ErrandSiteTuning.FreeBarColor);
                Note(thanks);
                CancelForestSiteHold(requireRelease: true);
                return true;
            }
            case ErrandGoalKind.Repair:
            {
                if (!ForestRun.Repair(siteIndex)) return false;
                GameAudio.Play(Snd.WoodChop);
                forestSiteVisuals?.ApplyRepairVisual(siteIndex);
                Floating(siteWorld + Vector3.up * 0.9f, "Cerca reparada", ErrandSiteTuning.RepairBarColor);
                Note("Tramo reparado");
                CancelForestSiteHold(requireRelease: true);
                return true;
            }
            case ErrandGoalKind.Track:
            {
                if (!ForestRun.Find(siteIndex)) return false;
                GameAudio.Play(Snd.Pickup);
                forestSiteVisuals?.RefreshTrackVisibility();

                int nextOrder = ForestRun.NextClue;
                if (nextOrder >= 0 && TryGetTrackSiteWorld(nextOrder, out Vector3 nextWorld))
                {
                    Vector3 refPos = Player ? Player.transform.position : siteWorld;
                    string compass = CompassWordSpanish(nextWorld - refPos);
                    Note($"Rastro: {compass}");
                    Floating(siteWorld + Vector3.up * 0.7f, compass, ErrandSiteTuning.TrackBarColor);
                }
                else
                {
                    Note("La guarida está cerca");
                    Floating(siteWorld + Vector3.up * 0.7f, "La guarida está cerca", ErrandSiteTuning.TrackBarColor);
                }
                CancelForestSiteHold(requireRelease: true);
                return true;
            }
            default:
                return false;
        }
    }

    bool TryGetTrackSiteWorld(int order, out Vector3 worldPos)
    {
        worldPos = Vector3.zero;
        if (ForestRun?.Sites == null || Cave == null) return false;
        for (int i = 0; i < ForestRun.Sites.Count; i++)
        {
            var s = ForestRun.Sites[i];
            if (s.Kind == ErrandGoalKind.Track && s.Order == order)
            {
                var (wx, wz) = Cave.CellToWorld(s.Position.X, s.Position.Z);
                worldPos = OnGround(wx, wz);
                return true;
            }
        }
        return false;
    }

    static float HoldSecondsForSite(ErrandGoalKind kind) => kind switch
    {
        ErrandGoalKind.Track => ErrandSiteTuning.TrackExamineSeconds,
        ErrandGoalKind.Repair => ErrandSiteTuning.RepairHoldSeconds,
        _ => ErrandSiteTuning.FreeHoldSeconds,
    };

    static string AlertLineForSite(ErrandGoalKind kind) => kind switch
    {
        ErrandGoalKind.Repair => AlertRepairLine,
        ErrandGoalKind.Track => AlertTrackLine,
        _ => AlertFreeLine,
    };

    string SiteInteractPrompt(int siteIndex)
    {
        if (ForestRun?.Sites == null || siteIndex < 0 || siteIndex >= ForestRun.Sites.Count) return "";
        var site = ForestRun.Sites[siteIndex];
        if (site.Kind == ErrandGoalKind.Repair && !ForestRun.CanRepair(siteIndex))
            return NeedRepairMaterialLine;
        if (InForestCombatAlert)
            return AlertLineForSite(site.Kind);
        return site.Kind switch
        {
            ErrandGoalKind.Free => "Mantén E para liberar",
            ErrandGoalKind.Repair => "Mantén E para reparar",
            ErrandGoalKind.Track => "Mantén E para examinar",
            _ => "",
        };
    }

    string FormatRepairMaterialsSuffix()
    {
        var goals = ForestRun?.Errand?.Goals;
        if (goals == null || goals.Count == 0) return "";
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var parts = new List<string>();
        for (int i = 0; i < goals.Count; i++)
        {
            var g = goals[i];
            if (g == null || g.Kind != ErrandGoalKind.Repair || string.IsNullOrEmpty(g.ItemId)) continue;
            if (!seen.Add(g.ItemId)) continue;
            parts.Add($"{Capitalize(ItemShortName(g.ItemId))}: {ForestRun.Carried(g.ItemId)}");
        }
        return parts.Count > 0 ? string.Join(" · ", parts) : "";
    }

    static string CompassWordSpanish(Vector3 delta)
    {
        float deg = Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg;
        if (deg < 0f) deg += 360f;
        if (deg < 22.5f || deg >= 337.5f) return "norte";
        if (deg < 67.5f) return "noreste";
        if (deg < 112.5f) return "este";
        if (deg < 157.5f) return "sureste";
        if (deg < 202.5f) return "sur";
        if (deg < 247.5f) return "suroeste";
        if (deg < 292.5f) return "oeste";
        return "noroeste";
    }

    void DrawSiteBar(float w, float h, float s)
    {
        if (!InForestOuting || !IsInteractingWithSite || ForestRun?.Sites == null || activeSiteIndex >= ForestRun.Sites.Count)
        {
            shownBars.Remove(SiteBarId);
            DrawFellBar(w, h, s);
            return;
        }
        shownBars.Remove(FellBarId);
        var site = ForestRun.Sites[activeSiteIndex];
        float fraction = SiteHoldProgress;
        float remaining = SiteHoldRemainingSeconds;

        float labelW = Mathf.Round(CastLabelWidth * s);
        float labelH = Mathf.Round(CastLabelHeight * s);
        float barW = Mathf.Round(CastBarWidth * s);
        float barH = Mathf.Round(CastBarHeight * s);
        float labelY = h * 0.5f + Mathf.Round(CastBarOffsetY * s);
        float barY = labelY + labelH + Mathf.Round(CastLabelGap * s);

        (string title, Color color) = site.Kind switch
        {
            ErrandGoalKind.Free => ("Liberando… cautivo", ErrandSiteTuning.FreeBarColor),
            ErrandGoalKind.Repair => ("Reparando… cerca", ErrandSiteTuning.RepairBarColor),
            ErrandGoalKind.Track => ("Examinando… rastro", ErrandSiteTuning.TrackBarColor),
            _ => ("Interactuando…", ForestGameTuning.PickupBarColor),
        };

        var labelRect = new Rect(w * 0.5f - labelW * 0.5f, labelY, labelW, labelH);
        Color prev = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.85f);
        GUI.Label(new Rect(labelRect.x + 1f, labelRect.y + 1f, labelRect.width, labelRect.height), title, centred);
        GUI.color = UiTheme.TextColor;
        GUI.Label(labelRect, title, centred);
        GUI.color = prev;

        shownBars[SiteBarId] = fraction;
        var barRect = new Rect(w * 0.5f - barW * 0.5f, barY, barW, barH);
        DrawFancyBar(barRect, SiteBarId, fraction, color, $"{remaining:0.0} s", ticks: false, isHealth: false);
    }

    Dictionary<string, int> DeliverableGatheredForReturn()
    {
        if (ForestRun == null) return null;
        var gathered = ForestRun.GatheredUnits();
        if (gathered == null || gathered.Count == 0) return gathered;

        // Exclude GoalIndex == -1 repair materials left on site and repair units already spent on fences.
        var noGoalPickups = new Dictionary<string, int>(StringComparer.Ordinal);
        var pickups = ForestRun.Pickups;
        for (int i = 0; i < pickups.Count; i++)
        {
            var pk = pickups[i];
            if (!pk.Taken || pk.GoalIndex != ErrandRunTuning.NoGoalIndex || string.IsNullOrEmpty(pk.ItemId))
                continue;
            noGoalPickups[pk.ItemId] = (noGoalPickups.TryGetValue(pk.ItemId, out int had) ? had : 0) + pk.Units;
        }

        var repairSpent = new Dictionary<string, int>(StringComparer.Ordinal);
        var goals = ForestRun.Errand?.Goals;
        var done = ForestRun.Done;
        if (goals != null && done != null)
        {
            for (int i = 0; i < goals.Count && i < done.Length; i++)
            {
                var g = goals[i];
                if (g == null || g.Kind != ErrandGoalKind.Repair || string.IsNullOrEmpty(g.ItemId) || done[i] <= 0)
                    continue;
                repairSpent[g.ItemId] = (repairSpent.TryGetValue(g.ItemId, out int had) ? had : 0) + done[i];
            }
        }

        if (noGoalPickups.Count == 0 && repairSpent.Count == 0)
            return gathered;

        var filtered = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var pair in gathered)
        {
            noGoalPickups.TryGetValue(pair.Key, out int siteMaterialUnits);
            repairSpent.TryGetValue(pair.Key, out int repairedUnits);
            int remaining = pair.Value - Math.Max(siteMaterialUnits, repairedUnits);
            if (remaining > 0)
                filtered[pair.Key] = remaining;
        }
        return filtered;
    }

    // ---------- Test helpers ----------

    public bool CompleteForestSiteForTest(int siteIndex) => CompleteForestSite(siteIndex);

    public GameObject ForestSiteObjectForTest(int siteIndex) => forestSiteVisuals?.SiteObjectForTest(siteIndex);

    public HerdSheep ForestSheepForTest(int siteIndex) => forestSiteVisuals?.SheepForSite(siteIndex);
}
