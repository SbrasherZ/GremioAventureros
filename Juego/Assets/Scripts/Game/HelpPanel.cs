using AdventurersGuild.Core;
using UnityEngine;

// Quick-Help Controls Legend toggled with [F1]: gives players and streamers an instant overview
// of all core guild, crafting, dungeon, and live-stream shortcuts.
public sealed class HelpPanel : GuildPanel
{
    public HelpPanel(GuildBootstrap hall) : base(hall) { }

    static readonly (string key, string es, string en)[] Hall =
    {
        ("E", "Usar lo que tienes delante", "Use what is in front of you"), ("Tab", "Personaje y mochila", "Character and bag"), ("B", "Construir y amueblar", "Build and furnish"), ("H", "Guía de muebles, al construir", "Furniture guide, while building"),
        ("G", "Habilidad del arma, en combate", "Weapon skill, in combat"), ("L", "Salir de la mazmorra despejada", "Leave the cleared dungeon"), ("O", "Elegir misión y salir", "Pick a mission and head out"), ("T", "Hablar con quien miras", "Talk to whom you look at"), ("I", "El pueblo", "The town"), ("P", "La Gaceta de ayer", "Yesterday's Gazette"), ("F1", "Esta ayuda", "This help"),
    };
    static readonly (string key, string es, string en)[] Panels =
    {
        ("F3", "Licencias y defensa del pueblo", "Licences and the town's defence"), ("F5", "Cocina, taberna y alquimia", "Kitchen, tavern and alchemy"), ("F7", "Subastas y torneos", "Auctions and tournaments"),
        ("F9", "Forja, fundición y armaduras", "Forge, smelting and armour"), ("F10", "Títulos y vía de clase", "Titles and class path"), ("F11", "El mundo hoy y banquetes", "The world today and feasts"),
        ("F2", "Chat simulado", "Simulated chat"), ("F4", "Comandos de Twitch y Kick", "Twitch and Kick commands"), ("F6", "Panel de transmisión", "Stream overlay"), ("F8", "Placa de aventurero en PNG", "Adventurer plaque as PNG"),
    };

    public override void Draw()
    {
        var r = HudKit.BeginMenu(900f, 518f, Loc.T("Ayuda rápida", "Quick help"), out bool close);
        float half = (r.width - HudKit.Px(84f)) * 0.5f, top = r.y + HudKit.Px(58f);
        Column(new Rect(r.x + HudKit.Px(28f), top, half, 0f), Loc.T("Jugar", "Play"), Hall);
        Column(new Rect(r.x + HudKit.Px(56f) + half, top, half, 0f), Loc.T("Abrir", "Open"), Panels);
        HudKit.EndMenu();
        if (close) ClosePanel();
    }

    static void Column(Rect at, string title, (string key, string es, string en)[] rows)
    {
        float y = HudKit.Heading(at.x, at.y, at.width, title), row = HudKit.Px(34f);
        foreach (var (key, es, en) in rows)
        {
            HudKit.Key(at.x, y + row * 0.5f, key);
            HudKit.Fit(new Rect(at.x + HudKit.Px(62f), y, at.width - HudKit.Px(62f), row), Loc.T(es, en), 15.5f, HudKit.White);
            y += row;
        }
    }
}
