using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// Interactive Display Mannequin: press E near a placed mannequin to mount/unmount a weapon from guild.Storage in 3D (+15% display value).
public partial class GuildBootstrap
{
    const float MannequinReach = 2.4f;
    bool showMannequinMenu;
    Transform activeMannequin;
    GameObject mountedPreview;
    Weapon mountedWeapon;

    Transform NearestMannequin()
    {
        if (!player) return null;
        Vector3 p = player.transform.position;
        float bestSq = MannequinReach * MannequinReach;
        Transform best = null;
        for (int i = 0; i < placed.Count; i++)
        {
            if (Catalog[placed[i].entry].model != FurnitureType.DisplayMannequin || !placed[i].piece) continue;
            var t = placed[i].piece.transform;
            Vector3 d = p - t.position;
            float sq = d.x * d.x + d.z * d.z;
            if (sq <= bestSq) { bestSq = sq; best = t; }
        }
        return best;
    }

    void UpdateMannequinMenu(Keyboard k)
    {
        if (mountedPreview) mountedPreview.transform.Rotate(0f, 38f * Time.deltaTime, 0f);
        if (k == null || CraftingMinigameHud.IsOpen) return;
        if (showMannequinMenu)
        {
            if (k.escapeKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame)
            {
                showMannequinMenu = false;
                Cursor.lockState = CursorLockMode.Locked;
            }
            return;
        }
        if (!building && !showPause && !showStorageMenu && !showAltarMenu && !showBossMenu
            && k.eKey.wasPressedThisFrame && NearestMannequin() is Transform man)
        {
            activeMannequin = man;
            showMannequinMenu = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    void MountWeaponOnMannequin(Transform man, Weapon w)
    {
        if (mountedPreview) Destroy(mountedPreview);
        mountedPreview = null;
        mountedWeapon = w;
        if (!man || w == null) return;
        mountedPreview = WeaponModel.Create(w);
        if (mountedPreview)
        {
            mountedPreview.transform.SetParent(man, false);
            mountedPreview.transform.localPosition = new Vector3(0f, 1.48f, -0.32f);
            mountedPreview.transform.localRotation = Quaternion.Euler(0f, 0f, 25f);
        }
        GuildSfx.PlayWoodPlace();
    }

    void DrawMannequinMenu()
    {
        if (!showMannequinMenu || guild == null) return;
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
            mountedWeapon != null
                ? Loc.T($"Exhibiendo: {mountedWeapon.Rarity} {mountedWeapon.Family} (+15% valor)", $"Showing: {mountedWeapon.Rarity} {mountedWeapon.Family} (+15% value)")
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
                showMannequinMenu = false;
                Cursor.lockState = CursorLockMode.Locked;
            }
            y += 32f * s;
            shown++;
        }

        if (mountedWeapon != null && GUI.Button(new Rect(x, box.yMax - pad - 28f * s, 140f * s, 28f * s), Loc.T("Quitar arma", "Clear"), UiTheme.Button))
            MountWeaponOnMannequin(activeMannequin, null);

        if (GUI.Button(new Rect(box.xMax - pad - 110f * s, box.yMax - pad - 28f * s, 110f * s, 28f * s), Loc.T("Cerrar [E]", "Close [E]"), UiTheme.Button))
        {
            showMannequinMenu = false;
            Cursor.lockState = CursorLockMode.Locked;
        }
    }
}
