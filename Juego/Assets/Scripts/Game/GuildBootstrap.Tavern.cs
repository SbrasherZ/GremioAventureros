using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// Living Tavern chaos & service loop: periodic floor messes (spilled mugs, muddy prints)
// that can be cleaned with [E] for tips & reputation, plus an optional hireable waiter (300c)
// that automatically cleans messes over time.
public partial class GuildBootstrap
{
    public readonly TavernServiceState TavernService = new TavernServiceState();
    readonly Dictionary<int, GameObject> tavernMessObjects = new Dictionary<int, GameObject>();
    float tavernMessTimer = 45f;
    const float TavernMessReach = 2.2f;

    void UpdateTavernService(Keyboard k)
    {
        if (guild == null || showMainMenu || showCreator) return;

        // Progressive waiter automation.
        if (TavernService.TickWaiter(Time.deltaTime, guild) > 0)
            SyncTavernMessVisuals();

        // Spawn a light mess periodically while the hall is active.
        tavernMessTimer -= Time.deltaTime;
        if (tavernMessTimer <= 0f && guild.Adventurers.Count > 0)
        {
            tavernMessTimer = 55f;
            float rx = (float)(rng.NextDouble() * 8.0 - 4.0);
            float rz = (float)(rng.NextDouble() * 6.0 - 3.0);
            var kind = (TavernMessKind)rng.Next(3);
            if (TavernService.SpawnMess(kind, rx, rz) is TavernMess m)
                SpawnMessVisual(m);
        }

        if (k != null && !building && !showPause && !showStorageMenu && !showAltarMenu && !showMannequinMenu
            && k.eKey.wasPressedThisFrame && NearestTavernMess() is TavernMess near)
        {
            if (TavernService.CleanMess(near.Id, guild))
            {
                GuildSfx.PlayCoinClink();
                Log(Loc.T($"¡Limpiaste la taberna! (+{TavernServiceState.CleanTipCopper}c, +{TavernServiceState.CleanReputation} Rep)",
                          $"Cleaned the tavern! (+{TavernServiceState.CleanTipCopper}c, +{TavernServiceState.CleanReputation} Rep)"));
                SyncTavernMessVisuals();
                Save();
            }
        }
    }

    TavernMess NearestTavernMess()
    {
        if (!player) return null;
        Vector3 p = player.transform.position;
        float bestSq = TavernMessReach * TavernMessReach;
        TavernMess best = null;
        foreach (var m in TavernService.Messes)
        {
            if (m.Cleaned) continue;
            float dx = p.x - m.X, dz = p.z - m.Z;
            float sq = dx * dx + dz * dz;
            if (sq <= bestSq) { bestSq = sq; best = m; }
        }
        return best;
    }

    void SpawnMessVisual(TavernMess m)
    {
        if (tavernMessObjects.ContainsKey(m.Id)) return;
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = $"TavernMess_{m.Kind}_{m.Id}";
        Destroy(go.GetComponent<Collider>());
        go.transform.position = new Vector3(m.X, 0.025f, m.Z);
        go.transform.localScale = new Vector3(0.55f, 0.015f, 0.55f);
        var r = go.GetComponent<Renderer>();
        if (r)
        {
            Color col = m.Kind switch
            {
                TavernMessKind.SpilledMug => new Color(0.72f, 0.48f, 0.14f, 0.78f),
                TavernMessKind.MuddyPrints => new Color(0.28f, 0.20f, 0.12f, 0.72f),
                _ => new Color(0.82f, 0.76f, 0.62f, 0.80f),
            };
            r.sharedMaterial = ProceduralMesh.MaterialFor(col, 0.15f, Color.black, false);
        }
        tavernMessObjects[m.Id] = go;
    }

    void SyncTavernMessVisuals()
    {
        foreach (var m in TavernService.Messes)
        {
            if (m.Cleaned && tavernMessObjects.TryGetValue(m.Id, out var go))
            {
                if (go) Destroy(go);
                tavernMessObjects.Remove(m.Id);
            }
        }
    }

    void DrawTavernPrompt()
    {
        if (showMainMenu || showCreator || showPause) return;
        var near = NearestTavernMess();
        if (near == null) return;
        float s = UiTheme.Scale;
        var box = new Rect((Screen.width - 260f * s) * 0.5f, Screen.height * 0.64f, 260f * s, 32f * s);
        GUI.Box(box, GUIContent.none, UiTheme.Window);
        GUI.Label(box, Loc.T("[E] Limpiar taberna (+5c, +2 Rep)", "[E] Clean tavern (+5c, +2 Rep)"), UiTheme.WindowSmall);
    }
}