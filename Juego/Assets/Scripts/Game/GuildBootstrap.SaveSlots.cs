using System.IO;
using AdventurersGuild.Core;
using UnityEngine;

// Three save slots (author request 2026-12-03): «Guardar partida» and «Cargar partida» in the pause menu, «Cargar partida»
// in the main menu, and a new game picks its slot. Each slot shows the guild's name, its rank and whether it is a
// single-player or a streamer game, so the two are not mixed up. The game keeps saving itself to the slot in play.
public partial class GuildBootstrap
{
    const int SaveSlotCount = 3;
    const string SaveSlotPref = "RanuraPartida";
    const float PauseSlotsHeight = 360f;
    const float SaveSlotButtonHeight = 54f;

    enum SlotAction { Save, Load, NewGame }

    SlotAction slotAction;
    int slotConfirm = -1;          // the filled slot waiting for «Sí, reemplazar»
    int pendingNewGameSlot = -1;   // where the new game goes; NewGame moves to it
    readonly string[] slotLines = new string[SaveSlotCount];
    readonly bool[] slotFilled = new bool[SaveSlotCount];
    readonly bool[] slotLost = new bool[SaveSlotCount]; // neither the save nor the one before it can be read

    static int CurrentSaveSlot => Mathf.Clamp(PlayerPrefs.GetInt(SaveSlotPref, 0), 0, SaveSlotCount - 1);

    static string SaveSlotPath(int slot) => Path.Combine(Application.persistentDataPath, $"partida_{slot + 1}.json");

    static ISaveRepository CurrentSlotRepository()
    {
        string old = Path.Combine(Application.persistentDataPath, "save.json"), first = SaveSlotPath(0);
        if (File.Exists(old) && !File.Exists(first)) File.Move(old, first); // the one save from before the slots becomes slot 1
        return new FileSaveRepository(SaveSlotPath(CurrentSaveSlot));
    }

    static void UseSaveSlot(int slot)
    {
        Repository = new FileSaveRepository(SaveSlotPath(slot));
        PlayerPrefs.SetInt(SaveSlotPref, slot);
        PlayerPrefs.Save();
    }

    bool GameInPlay => loadedFromSave || gamePlayed;

    void RefreshSaveSlots()
    {
        for (int i = 0; i < SaveSlotCount; i++)
        {
            slotFilled[i] = slotLost[i] = false;
            slotLines[i] = Loc.T("Vacía", "Empty");
            string path = SaveSlotPath(i);
            if (!File.Exists(path)) continue;
            slotFilled[i] = true;
            // Loading a save that cannot be read falls back to the one before it (SaveFormat.Load): the slot says so.
            if (SlotLine(path) is string line) slotLines[i] = line;
            else if (SlotLine(path + ".bak") is string before) slotLines[i] = before + Loc.T(" (guardado anterior)", " (previous save)");
            else
            {
                slotLost[i] = true;
                slotLines[i] = Loc.T("Partida dañada: no se puede cargar", "Corrupted save: it cannot be loaded");
            }
        }
    }

    // What a slot shows of a save, or null when there is none to read.
    static string SlotLine(string path)
    {
        if (!File.Exists(path)) return null;
        try
        {
            var d = SaveFormat.Read(File.ReadAllText(path));
            string name = string.IsNullOrWhiteSpace(d.GuildName) ? Guild.DefaultGuildName : d.GuildName;
            string mode = d.StreamerMode ? Loc.T("Modo Streamer", "Streamer mode") : Loc.T("Un jugador", "Single-player");
            return Loc.T($"«{name}» · Rango {d.GuildRank} · {mode}", $"\"{name}\" · Rank {d.GuildRank} · {mode}");
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"Could not read the save {path}: {e.Message}");
            return null;
        }
    }

    bool AnySaveSlotFilled()
    {
        for (int i = 0; i < SaveSlotCount; i++)
            if (File.Exists(SaveSlotPath(i))) return true;
        return false;
    }

    void OpenSaveSlots(SlotAction action)
    {
        slotAction = action;
        slotConfirm = -1;
        RefreshSaveSlots();
        pausePage = PausePage.Slots;
    }

    void DrawSaveSlots()
    {
        EnsurePauseStyles();
        float s = UiTheme.Scale;
        float btnH = Mathf.Round(PauseButtonHeight * s);
        float gap = Mathf.Round(6f * s);
        if (slotConfirm >= 0)
        {
            GUILayout.Label(Loc.T($"Ranura {slotConfirm + 1}: {slotLines[slotConfirm]}", $"Slot {slotConfirm + 1}: {slotLines[slotConfirm]}"), pauseHeadingStyle);
            GUILayout.Space(gap);
            GUILayout.Label(Loc.T("¿Reemplazarla? Se pierde esa partida.", "Overwrite it? That save will be lost."), UiTheme.WindowText);
            GUILayout.FlexibleSpace();
            GUILayout.BeginHorizontal();
            if (UiTheme.FitButton(Loc.T("Sí, reemplazar", "Yes, overwrite"), UiTheme.Button, btnH)) { int slot = slotConfirm; slotConfirm = -1; ActOnSlot(slot); }
            GUILayout.Space(gap);
            if (UiTheme.FitButton(Loc.T("No", "Cancel"), UiTheme.Button, btnH)) slotConfirm = -1;
            GUILayout.EndHorizontal();
            return;
        }

        float slotH = Mathf.Round(SaveSlotButtonHeight * s);
        for (int i = 0; i < SaveSlotCount; i++)
        {
            bool inPlay = i == CurrentSaveSlot && GameInPlay;
            bool usable = slotAction != SlotAction.Load || (slotFilled[i] && !slotLost[i]);
            string head = Loc.T($"Ranura {i + 1}{(inPlay ? "  (en juego)" : "")}", $"Slot {i + 1}{(inPlay ? "  (active)" : "")}");
            if (GUILayout.Button($"{head}\n{slotLines[i]}", usable ? UiTheme.Button : UiTheme.ButtonOff, GUILayout.Height(slotH)) && usable)
            {
                // Saving over the slot in play, or into an empty one, needs no question; anything else loses a game.
                bool overwrites = slotFilled[i] && slotAction != SlotAction.Load && !(slotAction == SlotAction.Save && inPlay);
                if (overwrites) slotConfirm = i;
                else ActOnSlot(i);
            }
            GUILayout.Space(gap);
        }
        GUILayout.FlexibleSpace();
        if (GUILayout.Button(Loc.T("Volver", "Back"), UiTheme.Button, GUILayout.Height(btnH)))
        {
            if (slotAction == SlotAction.NewGame) NewGameAsAdventurer = NewGameAsStreamer = false;
            pausePage = PausePage.Main;
        }
    }

    // The last write failed: told once, until one works again.
    public bool SaveFailing { get; private set; }

    // Before leaving the scene, which boots again from the save: with none written, what was played since the last one would be lost.
    bool SavedForSure()
    {
        SaveFailing = false; // a failure here is always told
        Save();
        return !SaveFailing;
    }

    void WriteSave(SaveData data)
    {
        try
        {
            Repository.Write(SaveFormat.Write(data));
            SaveFailing = false;
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"Could not save the game: {e.Message}");
            if (!SaveFailing) ShowFloatingNote(Loc.T("No se pudo guardar la partida: revisa el espacio en el disco", "The game could not be saved: check your free disk space"));
            SaveFailing = true;
        }
    }

    void ActOnSlot(int slot)
    {
        switch (slotAction)
        {
            case SlotAction.Save:
                int before = CurrentSaveSlot;
                UseSaveSlot(slot);
                bool saved = SavedForSure();
                if (!saved) UseSaveSlot(before); // the game goes on in the slot that holds it
                RefreshSaveSlots();
                if (saved) ShowFloatingNote(Loc.T($"Partida guardada en la ranura {slot + 1}", $"Saved to slot {slot + 1}"));
                break;
            case SlotAction.Load:
                LoadSaveSlot(slot);
                break;
            case SlotAction.NewGame:
                if (GameInPlay && slot != CurrentSaveSlot && !SavedForSure()) break;
                pendingNewGameSlot = slot;
                pausePage = PausePage.Main;
                OpenCreator(fromPause: showPause);
                break;
        }
    }

    void LoadSaveSlot(int slot)
    {
        if (showMainMenu && slot == CurrentSaveSlot && loadedFromSave) { CloseMainMenuAndResume(); return; } // already the one loaded
        if (GameInPlay && slot != CurrentSaveSlot && !SavedForSure()) return; // the game left behind stays in its own slot; reloading the one in play rolls back to its last save
        if (saveTimer.Pending) Save(); // which holds what was waiting to be written
        UseSaveSlot(slot);
        Time.timeScale = 1f;
        Paused = false;
        SceneSwitch.Load(ArenaBootstrap.GuildScene, BootAll, "GuildMaster Respawn", Loc.T("Cargando partida…", "Loading game…"));
    }

    // At the top of NewGame: the game being left is saved where it was, and the new one takes the chosen slot.
    void MoveToNewGameSlot()
    {
        if (pendingNewGameSlot < 0) return;
        if (pendingNewGameSlot != CurrentSaveSlot && GameInPlay) Save();
        UseSaveSlot(pendingNewGameSlot);
        pendingNewGameSlot = -1;
    }
}
