using System;
using System.IO;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

public partial class GuildBootstrap
{
    public static readonly StreamHypeState StreamHype = new StreamHypeState();
    public static readonly StreamPollState StreamPoll = new StreamPollState();

    bool showStreamOverlay;
    bool showAdventurerCard;
    string cardExportNotice;
    float cardExportNoticeUntil;
    float summoningBeamUntil;
    GameObject summoningBeamGo;

    void UpdateStreamOverlay()
    {
        float dt = Time.deltaTime;
        StreamHype.Tick(dt);
        string winner = StreamPoll.Tick(dt);
        if (winner != null)
        {
            Log(Loc.IsEnglish ? $"Community poll won: {winner}" : $"Encuesta del chat ganada: {winner}");
            ShowFloatingNote(Loc.T($"¡El chat eligió: {winner}!", $"Chat chose: {winner}!"));
        }
        if (summoningBeamGo && Time.unscaledTime >= summoningBeamUntil)
        {
            Destroy(summoningBeamGo);
            summoningBeamGo = null;
        }

        var k = Keyboard.current;
        if (k == null || building || showCreator || showClassMenu) return;
        if (k.f6Key.wasPressedThisFrame) showStreamOverlay = !showStreamOverlay;
        if (k.f8Key.wasPressedThisFrame) showAdventurerCard = !showAdventurerCard; // SyncSheetCursor frees the mouse and gives it back
    }

    public void TriggerSummoningBeam()
    {
        if (summoningBeamGo) Destroy(summoningBeamGo);
        summoningBeamGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        summoningBeamGo.name = "IsekaiSummoningBeam";
        Destroy(summoningBeamGo.GetComponent<Collider>());
        summoningBeamGo.transform.position = Circle + Vector3.up * 4.5f;
        summoningBeamGo.transform.localScale = new Vector3(2.2f, 4.5f, 2.2f);
        var r = summoningBeamGo.GetComponent<Renderer>();
        if (r) r.sharedMaterial = CombatFx.Transparent(new Color(0.42f, 0.86f, 1f, 0.28f), new Color(0.55f, 0.92f, 1f) * 2.2f);
        summoningBeamUntil = Time.unscaledTime + 2.4f;
    }

    // Compact Hype / Blessing bar when active or when overlay toggled (F6).
    bool StreamBoxShown => !(showOuting || showReports || showWall || showTown || showLog) // those lists take its side of the screen
        && (showStreamOverlay || StreamHype.BlessingActive || StreamPoll.Active || StreamHype.Value > 0);

    // Under the clock, over the list of who needs the player.
    static Rect StreamBox => new Rect(HudKit.Px(HudMargin + 6f), HudKit.Px(HudMargin + ClockHeight + 8f), HudKit.Px(250f), HudKit.Px(StreamPoll.Active ? 158f : 86f));

    void DrawStreamOverlay()
    {
        if (guild == null) return;
        float s = UiTheme.Scale;

        if (StreamBoxShown)
        {
            var rect = StreamBox;
            float pw = rect.width;
            GUILayout.BeginArea(rect, UiTheme.Window);
            GUILayout.Label(
                StreamHype.BlessingActive
                    ? Loc.T($"¡BENDICIÓN DEL CHAT! ({StreamHype.BuffSecondsLeft:0}s)", $"CHAT BLESSING! ({StreamHype.BuffSecondsLeft:0}s)")
                    : Loc.T($"HYPE DEL STREAM: {StreamHype.Value}/100", $"STREAM HYPE: {StreamHype.Value}/100"),
                UiTheme.WindowSmall);

            var barRect = GUILayoutUtility.GetRect(pw - 24f * s, 10f * s);
            GUI.color = new Color(0f, 0f, 0f, 0.55f);
            GUI.DrawTexture(barRect, Texture2D.whiteTexture);
            GUI.color = StreamHype.BlessingActive ? new Color(1f, 0.85f, 0.22f) : new Color(0.48f, 0.35f, 1f);
            GUI.DrawTexture(new Rect(barRect.x, barRect.y, barRect.width * (StreamHype.BlessingActive ? 1f : StreamHype.Share), barRect.height), Texture2D.whiteTexture);
            GUI.color = Color.white;

            if (StreamPoll.Active)
            {
                GUILayout.Label($"{StreamPoll.Question} ({StreamPoll.SecondsLeft:0}s)", UiTheme.WindowSmall);
                int total = Mathf.Max(1, StreamPoll.TotalVotes);
                for (int i = 0; i < StreamPoll.Options.Length; i++)
                {
                    int pct = Mathf.RoundToInt(StreamPoll.Counts[i] * 100f / total);
                    GUILayout.Label($"!votar {i + 1}: {StreamPoll.Options[i]} — {StreamPoll.Counts[i]} ({pct}%)", UiTheme.WindowSmall);
                }
            }
            else if (showStreamOverlay)
            {
                if (GUILayout.Button(Loc.T("Iniciar Encuesta del Chat", "Start Chat Poll"), UiTheme.Button))
                    StreamPoll.Start(
                        Loc.T("Decreto del Gremio:", "Guild Decree:"),
                        new[] { Loc.T("Festival de Taberna", "Tavern Feast"), Loc.T("Doble EXP en Encargos", "Double Errand XP"), Loc.T("Caza del Tesoro", "Treasure Hunt") });
            }
            GUILayout.EndArea();
        }

        if (showAdventurerCard) DrawAdventurerCardModal(s);
    }

    void DrawAdventurerCardModal(float s)
    {
        float cw = Mathf.Min(Mathf.Round(460f * s), Screen.width - 40f);
        float ch = Mathf.Min(Mathf.Round(340f * s), Screen.height - 40f);
        var rect = new Rect((Screen.width - cw) * 0.5f, (Screen.height - ch) * 0.5f, cw, ch);
        string weaponName = guild.PlayerGear?.MainHand?.Weapon is Weapon mw ? DisplayText.WeaponName(mw) : "—";
        var card = AdventurerCardBuilder.Build(guild, weaponName);

        GUILayout.BeginArea(rect, UiTheme.Window);
        GUILayout.Label(Loc.T("PLACA DE AVENTURERO (F8)", "ADVENTURER PLAQUE (F8)"), UiTheme.WindowTitle);
        GUILayout.Space(6f * s);
        GUILayout.Label(Loc.T($"Nombre: {card.Name}  ·  Rango [{card.Rank}]", $"Name: {card.Name}  ·  Rank [{card.Rank}]"), UiTheme.WindowTitle);
        GUILayout.Label(Loc.T($"Gremio: {card.GuildName}  ·  Clase: {DisplayText.Of(card.Class)} (Nv {card.Level})", $"Guild: {card.GuildName}  ·  Class: {DisplayText.Of(card.Class)} (Lv {card.Level})"), UiTheme.WindowSmall);
        string kingdomName = Kingdoms.Of(card.Kingdom)?.Name ?? card.Kingdom.ToString();
        GUILayout.Label(Loc.T($"Reino: {kingdomName}  ·  Monedas: {Currency.Format(card.Copper)}", $"Kingdom: {kingdomName}  ·  Coins: {Currency.Format(card.Copper)}"), UiTheme.WindowSmall);
        GUILayout.Label(Loc.T($"Arma principal: {card.BestWeaponName} {card.WeaponEpithet}", $"Main weapon: {card.BestWeaponName} {card.WeaponEpithet}"), UiTheme.WindowSmall);
        GUILayout.Label(Loc.T($"Mazmorras completadas: {card.DungeonsCompleted}  ·  Bestiario: {card.BestiaryKills} bajas", $"Dungeons cleared: {card.DungeonsCompleted}  ·  Bestiary: {card.BestiaryKills} kills"), UiTheme.WindowSmall);

        GUILayout.FlexibleSpace();
        if (!string.IsNullOrEmpty(cardExportNotice) && Time.unscaledTime < cardExportNoticeUntil)
            GUILayout.Label(cardExportNotice, UiTheme.WindowSmall);
        GUILayout.BeginHorizontal();
        if (GUILayout.Button(Loc.T("Guardar captura PNG", "Save PNG snapshot"), UiTheme.Button))
        {
            string dir = Path.Combine(Application.persistentDataPath, "Placas");
            Directory.CreateDirectory(dir);
            string file = Path.Combine(dir, $"placa_{DateTime.Now:yyyyMMdd_HHmmss}.png");
            ScreenCapture.CaptureScreenshot(file);
            cardExportNotice = Loc.T($"Guardada en: {file}", $"Saved to: {file}");
            cardExportNoticeUntil = Time.unscaledTime + 5f;
        }
        if (GUILayout.Button(Loc.T("Cerrar", "Close"), UiTheme.Button))
            showAdventurerCard = false;
        GUILayout.EndHorizontal();
        GUILayout.EndArea();
    }
}
