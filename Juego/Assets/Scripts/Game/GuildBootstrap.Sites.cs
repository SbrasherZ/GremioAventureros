using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using UnityEngine;

// 3D models on the stone esplanade for the guild's building sites (rules in Guild.Town.cs and TownPlan.cs).
public partial class GuildBootstrap
{
    readonly Dictionary<int, (GameObject model, GuildSiteKind kind, bool building)> guildSites =
        new Dictionary<int, (GameObject, GuildSiteKind, bool)>();
    Guild guildSitesGuild;
    TownPlan guildSitesPlan;
    int guildSitesSeed = int.MinValue;

    public IReadOnlyDictionary<int, (GameObject model, GuildSiteKind kind, bool building)> GuildSites => guildSites;
    public GameObject GuildSiteModel(int siteId) => guildSites.TryGetValue(siteId, out var entry) ? entry.model : null;

    public List<Vector3> FinishedParkCenters()
    {
        var centers = new List<Vector3>();
        if (guild == null || !HasTerritory() || territory.Plan == null) return centers;
        foreach (var pair in guild.Sites)
        {
            var state = pair.Value;
            if (state == null || state.Building || state.Kind != GuildSiteKind.Park) continue;
            var site = territory.Plan.Site(pair.Key);
            if (site != null)
                centers.Add(new Vector3((float)site.Center.X, 1f, (float)site.Center.Z));
        }
        return centers;
    }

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
            var (model, kind, building) = guildSites[siteId];
            if (guild.Sites.TryGetValue(siteId, out var state) && state != null
                && territory.Plan.Site(siteId) != null
                && state.Kind == kind && state.Building == building && model)
                continue;
            if (model) Destroy(model);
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
            var go = GuildSiteModels.Build(state.Kind, state.Building, siteStyle, siteSeed);
            go.name = GuildSiteModels.SpanishName(state.Kind, state.Building);
            Vector3 center = new Vector3((float)site.Center.X, 0f, (float)site.Center.Z);
            float rad = (float)site.FacingDegrees * Mathf.Deg2Rad;
            Vector3 facingDir = new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad));
            go.transform.SetPositionAndRotation(center, Quaternion.LookRotation(facingDir, Vector3.up));
            guildSites[siteId] = (go, state.Kind, state.Building);
        }
    }

    void ClearGuildSites()
    {
        foreach (var (model, _, _) in guildSites.Values)
            if (model) Destroy(model);
        guildSites.Clear();
        guildSitesGuild = null;
        guildSitesPlan = null;
    }
}
