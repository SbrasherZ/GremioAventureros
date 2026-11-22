using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using UnityEngine;

// 3D models on the stone esplanade for the guild's building sites (rules in Guild.Town.cs and TownPlan.cs).
public partial class GuildBootstrap
{
    readonly Dictionary<int, (GameObject model, GuildSiteKind kind, bool building, int level, bool upgrading)> guildSites =
        new Dictionary<int, (GameObject, GuildSiteKind, bool, int, bool)>();
    Guild guildSitesGuild;
    TownPlan guildSitesPlan;
    int guildSitesSeed = int.MinValue;

    public IReadOnlyDictionary<int, (GameObject model, GuildSiteKind kind, bool building, int level, bool upgrading)> GuildSites => guildSites;
    public GameObject GuildSiteModel(int siteId) => guildSites.TryGetValue(siteId, out var entry) ? entry.model : null;

    public List<Vector3> FinishedSiteCenters(GuildSiteKind kind)
    {
        var centers = new List<Vector3>();
        if (guild == null || !HasTerritory() || territory.Plan == null) return centers;
        foreach (var pair in guild.Sites)
        {
            var state = pair.Value;
            if (state == null || state.Building || state.Kind != kind) continue;
            var site = territory.Plan.Site(pair.Key);
            if (site != null)
                centers.Add(new Vector3((float)site.Center.X, 1f, (float)site.Center.Z));
        }
        return centers;
    }

    public List<Vector3> FinishedParkCenters() => FinishedSiteCenters(GuildSiteKind.Park);

    public List<(Vector3 spot, Vector3 facing)> FairStallSpotsWithFacing()
    {
        var stalls = new List<(Vector3, Vector3)>();
        if (guild == null || !HasTerritory() || territory.Plan == null) return stalls;
        foreach (var pair in guild.Sites.OrderBy(p => p.Key))
        {
            var state = pair.Value;
            if (state == null || state.Building || state.Kind != GuildSiteKind.Fair) continue;
            var site = territory.Plan.Site(pair.Key);
            if (site == null) continue;
            Vector3 siteCenter = new Vector3((float)site.Center.X, 0f, (float)site.Center.Z);
            float rad = (float)site.FacingDegrees * Mathf.Deg2Rad;
            Vector3 facingDir = new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad));
            Quaternion rot = Quaternion.LookRotation(facingDir, Vector3.up);
            Vector2[] centers = GuildSiteModels.FairStallCenters(state.Level);
            for (int i = 0; i < centers.Length; i++)
            {
                Vector2 local = centers[i];
                Vector3 spot = siteCenter + rot * new Vector3(local.x, 1f, local.y + GuildSiteModels.FairKeeperOffsetZ);
                stalls.Add((spot, facingDir));
            }
        }
        return stalls;
    }

    public const int TemplePraySpotCount = 5;
    public const float TemplePrayStepClearanceZ = 0.65f;
    public const float TemplePraySpanShareX = 0.8f;

    public List<Vector3> FairStallSpots()
    {
        var entries = FairStallSpotsWithFacing();
        var spots = new List<Vector3>(entries.Count);
        for (int i = 0; i < entries.Count; i++)
            spots.Add(entries[i].spot);
        return spots;
    }

    public List<(Vector3 spot, Vector3 facing)> TemplePraySpotsWithFacing()
    {
        var spots = new List<(Vector3, Vector3)>();
        if (guild == null || !HasTerritory() || territory.Plan == null) return spots;
        float stepsFrontZ = GuildSiteModels.TemplePlatformCenterZ
            + GuildSiteModels.TemplePlatformDepth * 0.5f
            + GuildSiteModels.TempleStepCount * GuildSiteModels.TempleStepDepth;
        float localZ = stepsFrontZ + TemplePrayStepClearanceZ;
        float halfSpanX = GuildSiteModels.TempleStepWidth * 0.5f * TemplePraySpanShareX;
        foreach (var pair in guild.Sites.OrderBy(p => p.Key))
        {
            var state = pair.Value;
            if (state == null || state.Building || state.Kind != GuildSiteKind.Temple) continue;
            var site = territory.Plan.Site(pair.Key);
            if (site == null) continue;
            Vector3 siteCenter = new Vector3((float)site.Center.X, 0f, (float)site.Center.Z);
            float rad = (float)site.FacingDegrees * Mathf.Deg2Rad;
            Vector3 outward = new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad));
            Quaternion rot = Quaternion.LookRotation(outward, Vector3.up);
            Vector3 inward = -outward;
            for (int i = 0; i < TemplePraySpotCount; i++)
            {
                float t = TemplePraySpotCount > 1 ? i / (float)(TemplePraySpotCount - 1) - 0.5f : 0f;
                float localX = t * 2f * halfSpanX;
                Vector3 spot = siteCenter + rot * new Vector3(localX, 1f, localZ);
                spots.Add((spot, inward));
            }
        }
        return spots;
    }

    public List<Vector3> TemplePraySpots()
    {
        var entries = TemplePraySpotsWithFacing();
        var spots = new List<Vector3>(entries.Count);
        for (int i = 0; i < entries.Count; i++)
            spots.Add(entries[i].spot);
        return spots;
    }

    public void SaySparVictory(AdventurerNpc npc, string line = "Gané esta vez.") =>
        ShowBubble(npc, line);

    public void UpdateGuildSites()
    {
        bool ready = guild != null && HasTerritory() && territory.Plan != null;
        if (!ready || guildSitesGuild != guild || guildSitesPlan != territory.Plan || guildSitesSeed != hallSeed)
        {
            ClearGuildSites();
            if (!ready) return;
            guildSitesGuild = guild;
            guildSitesPlan = territory.Plan;
            guildSitesSeed = hallSeed;
        }

        guild.SetSiteCount(territory.Plan);

        foreach (int siteId in guildSites.Keys.ToList())
        {
            var (model, kind, building, level, upgrading) = guildSites[siteId];
            if (guild.Sites.TryGetValue(siteId, out var state) && state != null
                && territory.Plan.Site(siteId) != null
                && state.Kind == kind && state.Building == building
                && state.Level == level && state.Upgrading == upgrading && model)
                continue;
            if (model)
            {
                RemoveWorkersFor(model);
                Destroy(model);
            }
            guildSites.Remove(siteId);
        }

        var siteStyle = style ?? FurnitureStyle.FromSeed(hallSeed);
        foreach (var pair in guild.Sites)
        {
            int siteId = pair.Key;
            var state = pair.Value;
            if (state == null || guildSites.ContainsKey(siteId)) continue;
            var site = territory.Plan.Site(siteId);
            if (site == null) continue;

            int siteSeed = unchecked(hallSeed * 31 + siteId * 997 + (int)state.Kind * 13);
            var go = GuildSiteModels.Build(state.Kind, state.Building, siteStyle, siteSeed, state.Level, state.Upgrading);
            go.name = GuildSiteModels.SpanishName(state.Kind, state.Building);
            Vector3 center = new Vector3((float)site.Center.X, 0f, (float)site.Center.Z);
            float rad = (float)site.FacingDegrees * Mathf.Deg2Rad;
            Vector3 facingDir = new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad));
            go.transform.SetPositionAndRotation(center, Quaternion.LookRotation(facingDir, Vector3.up));
            if (state.Kind == GuildSiteKind.Fair && !state.Building && state.Upgrading)
                SpawnFairUpgradeWorkers(go, siteSeed);
            guildSites[siteId] = (go, state.Kind, state.Building, state.Level, state.Upgrading);
        }
    }

    void SpawnFairUpgradeWorkers(GameObject siteGo, int siteSeed)
    {
        Vector3 work = GuildSiteModels.FairUpgradeWorkCenter;
        float offset = GuildSiteModels.FairUpgradeWorkerOffsetX;
        SpawnHammerWorker(siteGo, new Vector3(work.x - offset, 1f, work.z - 0.1f), new Vector3(work.x - 0.25f, 1f, work.z), unchecked(siteSeed * 17 + 1));
        SpawnHammerWorker(siteGo, new Vector3(work.x + offset, 1f, work.z + 0.1f), new Vector3(work.x + 0.25f, 1f, work.z), unchecked(siteSeed * 17 + 2));
    }

    void ClearGuildSites()
    {
        foreach (var (model, _, _, _, _) in guildSites.Values)
        {
            if (model)
            {
                RemoveWorkersFor(model);
                Destroy(model);
            }
        }
        guildSites.Clear();
        guildSitesGuild = null;
        guildSitesPlan = null;
    }
}
