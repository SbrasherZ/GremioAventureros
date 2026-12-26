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
        float s = UiTheme.Scale;
        float w = 460f * s, h = 380f * s;
        var box = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);
        GUI.Box(box, GUIContent.none, UiTheme.Window);
        GUI.Box(box, GUIContent.none, UiTheme.Window);
        UiTheme.Corners(box);

        float pad = 16f * s, x = box.x + pad, y = box.y + pad, iw = w - pad * 2f;
        GUI.Label(new Rect(x, y, iw, 28f * s), Loc.T("[ Maniquí de Exhibición ]", "[ Display Mannequin ]"), UiTheme.WindowTitle);
        y += 32f * s;
        GUI.Label(new Rect(x, y, iw, 22f * s),
            guild.MannequinWeapon != null
                ? Loc.T($"Exhibiendo: {guild.MannequinWeapon.Rarity} {guild.MannequinWeapon.Family}", $"Showing: {guild.MannequinWeapon.Rarity} {guild.MannequinWeapon.Family}")
                : Loc.T("Elige un arma del almacén para exhibir en 3D:", "Pick a weapon from storage to display in 3D:"),
            UiTheme.WindowSmall);
        y += 26f * s;

        int shown = 0;
        for (int i = 0; i < guild.Storage.Count && shown < 7; i++)
        {
            var wp = guild.Storage[i];
            if (wp == null) continue;
            if (GUI.Button(new Rect(x, y, iw, 28f * s), $"{wp.Rarity} {wp.Family}", UiTheme.Button))
            {
                MountWeaponOnMannequin(activeMannequin, wp);
                GuildSfx.PlayWoodPlace();
                Save();
                ClosePanel();
            }
            y += 32f * s;
            shown++;
        }

        if (guild.MannequinWeapon != null && GUI.Button(new Rect(x, box.yMax - pad - 28f * s, 140f * s, 28f * s), Loc.T("Quitar arma", "Clear"), UiTheme.Button))
        {
            MountWeaponOnMannequin(activeMannequin, null);
            Save();
        }

        if (GUI.Button(new Rect(box.xMax - pad - 110f * s, box.yMax - pad - 28f * s, 110f * s, 28f * s), Loc.T("Cerrar [E]", "Close [E]"), UiTheme.Button))
        {
            ClosePanel();
        }
    }
}
