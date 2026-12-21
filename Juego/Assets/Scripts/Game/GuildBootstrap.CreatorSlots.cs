using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Creator design slots (author, 2026-11-26): save the look being made and load it back later, kept in a file beside the
// save and shared by every new game. A design is the look's values and its sex; the name is not part of it.
public partial class GuildBootstrap
{
    const int CreatorDesignSlotCount = 5;
    const float CreatorDesignPanelWidth = 420f;
    const float CreatorDesignRowHeight = 34f;
    const string CreatorDesignFile = "disenos_personaje.json";

    [Serializable] class CreatorDesign { public bool Used; public bool Female; public string[] Keys; public int[] Values; }
    [Serializable] class CreatorDesignBook { public CreatorDesign[] Slots; }

    bool showCreatorDesigns;
    CreatorDesignBook creatorDesigns;

    static string CreatorDesignPath => Path.Combine(Application.persistentDataPath, CreatorDesignFile);

    CreatorDesignBook CreatorDesigns()
    {
        if (creatorDesigns != null) return creatorDesigns;
        try
        {
            if (File.Exists(CreatorDesignPath))
                creatorDesigns = JsonUtility.FromJson<CreatorDesignBook>(File.ReadAllText(CreatorDesignPath));
        }
        catch (Exception e) { Debug.LogWarning($"Creator designs unreadable, starting empty: {e.Message}"); }
        creatorDesigns ??= new CreatorDesignBook();
        if (creatorDesigns.Slots == null || creatorDesigns.Slots.Length != CreatorDesignSlotCount)
        {
            var slots = new CreatorDesign[CreatorDesignSlotCount];
            for (int i = 0; i < slots.Length; i++)
                slots[i] = creatorDesigns.Slots != null && i < creatorDesigns.Slots.Length && creatorDesigns.Slots[i] != null
                    ? creatorDesigns.Slots[i] : new CreatorDesign();
            creatorDesigns.Slots = slots;
        }
        return creatorDesigns;
    }

    void SaveCreatorDesign(int slot)
    {
        var d = CreatorDesigns().Slots[slot];
        d.Used = true;
        d.Female = draftLook.Female;
        d.Keys = new string[draftLook.Values.Count];
        d.Values = new int[draftLook.Values.Count];
        int i = 0;
        foreach (var kv in draftLook.Values) { d.Keys[i] = kv.Key; d.Values[i] = kv.Value; i++; }
        try { File.WriteAllText(CreatorDesignPath, JsonUtility.ToJson(creatorDesigns)); }
        catch (Exception e) { Debug.LogWarning($"Creator design not saved: {e.Message}"); }
    }

    void LoadCreatorDesign(int slot)
    {
        var d = CreatorDesigns().Slots[slot];
        if (!d.Used || d.Keys == null || d.Values == null) return;
        var values = new Dictionary<string, int>(StringComparer.Ordinal);
        for (int i = 0; i < d.Keys.Length && i < d.Values.Length; i++) values[d.Keys[i]] = d.Values[i];
        draftLook.Values = values;
        draftLook.Female = d.Female;
    }

    void DrawCreatorDesigns(float s, float margin, float bottomH)
    {
        if (!showCreatorDesigns) return;
        float w = Mathf.Round(CreatorDesignPanelWidth * s);
        float rowH = Mathf.Round(CreatorDesignRowHeight * s);
        float btnW = Mathf.Round(CreatorActionButtonWidth * s);
        float h = rowH * (CreatorDesignSlotCount + 1) + Mathf.Round(CreatorRowGap * s) * 4f;
        var area = new Rect((Screen.width - w) * 0.5f, Screen.height - bottomH - margin * 2f - h, w, h);
        var book = CreatorDesigns();
        GUILayout.BeginArea(area);
        GUILayout.BeginVertical(UiTheme.Window);
        GUILayout.Label(Loc.T("Diseños guardados", "Saved designs"), UiTheme.WindowTitle);
        for (int i = 0; i < CreatorDesignSlotCount; i++)
        {
            var d = book.Slots[i];
            GUILayout.BeginHorizontal();
            GUILayout.Label($"{i + 1}. " + (d.Used ? (d.Female ? Loc.T("Mujer", "Female") : Loc.T("Hombre", "Male")) : Loc.T("Vacía", "Empty")), UiTheme.WindowText, GUILayout.Height(rowH));
            GUILayout.FlexibleSpace();
            if (UiTheme.FitButton(Loc.T("Guardar", "Save"), UiTheme.Button, btnW, rowH)) SaveCreatorDesign(i);
            if (UiTheme.FitButton(Loc.T("Cargar", "Load"), d.Used ? UiTheme.Button : UiTheme.ButtonOff, btnW, rowH) && d.Used) LoadCreatorDesign(i);
            GUILayout.EndHorizontal();
        }
        GUILayout.EndVertical();
        UiTheme.Corners(GUILayoutUtility.GetLastRect());
        GUILayout.EndArea();
    }
}
