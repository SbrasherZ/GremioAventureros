using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// Interactive Display Mannequin: press E near a placed mannequin to mount/unmount a weapon from guild.Storage in 3D for show.
public sealed class MannequinPanel : GuildPanel
{
    public MannequinPanel(GuildBootstrap hall) : base(hall) { }

    const float MannequinReach = 2.4f;
    Transform activeMannequin;
    GameObject mountedPreview;
    Weapon previewed; // what mountedPreview shows

    public override void Tick(Keyboard k)
    {
        if (mountedPreview) mountedPreview.transform.Rotate(0f, 38f * Time.deltaTime, 0f);
        // After a load the saved weapon goes back on a stand; one sold or handed out leaves it.
        if (guild.MannequinWeapon != null && !guild.Storage.Contains(guild.MannequinWeapon)) guild.MannequinWeapon = null;
        if (guild.MannequinWeapon != previewed || (previewed != null && !mountedPreview))
        {
            var stand = hall.NearestPiece(FurnitureType.DisplayMannequin);
            if (stand || guild.MannequinWeapon == null) MountWeaponOnMannequin(stand, guild.MannequinWeapon);
        }
        if (k == null || CraftingMinigameHud.IsOpen) return;
        if (k.eKey.wasPressedThisFrame && hall.CanOpenPanel && hall.NearestPiece(FurnitureType.DisplayMannequin, MannequinReach) is Transform man
            && hall.OpenPanel(GuildBootstrap.Panel.Mannequin)) activeMannequin = man;
    }

    void MountWeaponOnMannequin(Transform man, Weapon w)
    {
        if (mountedPreview) UnityEngine.Object.Destroy(mountedPreview);
        mountedPreview = null;
        guild.MannequinWeapon = previewed = w;
        if (!man || w == null) return;
        mountedPreview = WeaponModel.Create(w);
        if (mountedPreview)
        {
            mountedPreview.transform.SetParent(man, false);
            mountedPreview.transform.localPosition = new Vector3(0f, 1.48f, -0.32f);
            mountedPreview.transform.localRotation = Quaternion.Euler(0f, 0f, 25f);
        }
    }

    public override void Draw()
    {
        var r = HudKit.BeginMenu(1000f, 560f, Loc.T("Maniquí", "Mannequin"), out bool close);
        var page = new Rect(r.x + HudKit.Px(26f), r.y + HudKit.Px(56f), r.width - HudKit.Px(52f), r.height - HudKit.Px(76f));
        HudKit.Fit(new Rect(page.x, page.y, page.width, HudKit.Px(26f)), Loc.T("Elige el arma del almacén que quieres lucir en el salón.", "Pick the weapon from storage to show off in the hall."), 15f, HudKit.Dim);
        page.yMin += HudKit.Px(38f);
        var goods = new List<GuildBootstrap.Good>();
        foreach (var w in guild.Storage)
        {
            if (w == null) continue;
            var weapon = w;
            bool shown = guild.MannequinWeapon == weapon;
            var g = hall.WeaponGood("maniqui", weapon);
            if (shown) { g.Corner = Loc.T("en el maniquí", "on the stand"); g.CornerColor = HudKit.Gold; }
            goods.Add(g.Can(shown ? Loc.T("Quitarla", "Take it down") : Loc.T("Ponerla en el maniquí", "Put it on the stand"), () =>
            {
                MountWeaponOnMannequin(activeMannequin, shown ? null : weapon);
                GuildSfx.PlayWoodPlace();
                Save();
                if (!shown) ClosePanel();
            }, look: shown ? HudKit.Look.Dark : HudKit.Look.Gold));
        }
        hall.DrawGoods(page, goods, Loc.T("No hay armas en el almacén.", "No weapons in storage."));
        HudKit.EndMenu();
        if (close) ClosePanel();
    }
}
