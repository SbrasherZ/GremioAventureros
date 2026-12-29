using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// Tab: the guild's own inventory screen (GuildBootstrap.CreateInventoryHost) on the Boss's guild data (BossGuild). Nothing pauses
// (the game will be multiplayer): while it is open the mouse is free, the Boss stands still and the view does not turn, and the
// enemies can still hit him. What changes there (gear, stats, skills, passives) takes effect on the arena's player at once and
// goes back to the guild with the pack.
public sealed partial class ArenaBootstrap
{
    GuildBootstrap inventoryHost;
    bool inventoryShown, inventoryInputBefore, inventoryChanged, inventoryHadTorchBefore;
    string inventorySkillKey;

    public bool InventoryOpen => inventoryHost && inventoryHost.InventoryMenuShown;

    // True while the inventory has the keys (open, or opened or closed this frame): the arena's other keys wait.
    bool InventoryKeys(Keyboard k)
    {
        if (BossGuild == null || !Player) return false;
        TickInventory();
        if (InventoryOpen)
        {
            if (k.tabKey.wasPressedThisFrame || k.escapeKey.wasPressedThisFrame)
            {
                inventoryHost.CloseHostedInventory();
                TickInventory();
            }
            return true;
        }
        // Like the C panel: one owner of the input at a time, or the saved value goes stale and the player stays frozen.
        if (!k.tabKey.wasPressedThisFrame || BuildPanelOpen || investigateAccuseOpen || cryptFadePhase != CryptFadePhase.None || !Player.Alive) return false;
        Transform camTf = Player.View ? Player.View.transform : Camera.main ? Camera.main.transform : null;
        var playerController = Player.GetComponent<CharacterController>();
        if (!inventoryHost) inventoryHost = GuildBootstrap.CreateInventoryHost(BossGuild, QuickStory, () => inventoryChanged = true, playerController, camTf);
        else inventoryHost.SetHostRefs(playerController, camTf);
        bool pending = inventoryChanged; // a change still waiting for the player to get up
        inventoryHost.OpenHostedInventory();
        inventoryChanged = pending; // opening refreshes the panel: nothing changed yet
        inventoryHadTorchBefore = HasActiveTorchInHand;
        inventorySkillKey = BossSkillPicks == null ? "" : string.Join(",", BossSkillPicks);
        if (!InventoryOpen) return true;
        inventoryShown = true;
        inventoryInputBefore = Player.InputEnabled;
        Player.InputEnabled = false;
        Cursor.lockState = CursorLockMode.None;
        return true;
    }

    // Every frame: applies what the screen changed, and gives the keys back once it closed (Tab, Esc or its Cerrar button).
    void TickInventory()
    {
        // Re-equipping resets the action: it would revive the dead or stand up the thrown, so it waits until they recover.
        if (inventoryChanged && Player.Alive && !(Player.Current is ArenaPlayer.Action.Airborne or ArenaPlayer.Action.Down))
        {
            inventoryChanged = false;
            ApplyInventoryChanges();
        }
        if (!inventoryShown || InventoryOpen) return;
        inventoryShown = false;
        if (Player) Player.InputEnabled = inventoryInputBefore;
        Cursor.lockState = CursorLockMode.Locked;
    }

    void ApplyInventoryChanges()
    {
        if (BossGuild == null || !Player) return;
        BossSkillPicks = BossGuild.ClassPending ? null : BossGuild.PlayerSkillPicks.ToArray();
        BossPassives = BossGuild.PlayerPassives.Ranks();
        if (LoadoutIndex == BossLoadout) // the practice arena's test weapons stay as they are
        {
            var c = BossClass ?? AdventurerClass.Warrior;
            if (Player.Passives.Build.Class != c) Player.Passives.Build.SetClass(c);
            Player.Passives.Build.Load(BossPassives);
            string skillKey = BossSkillPicks == null ? "" : string.Join(",", BossSkillPicks);
            if (BossSkillPicks != null && skillKey != inventorySkillKey) // a new bar only for new picks: the cooldowns stay
                Player.UseSkillSet(SkillChoice.Order(c, BossSkillPicks), SkillChoice.Clean(c, BossSkillPicks).Count);
            inventorySkillKey = skillKey;
            if (BossStats != null) Player.UpdateStats(BossStats.Copy());
            Player.EquipBoss(BossGear, sameFight: true);
            SyncPlayerTorchFromGear(inventoryHadTorchBefore);
            inventoryHadTorchBefore = HasActiveTorchInHand;
        }
        Player.AttachBody(BossLook ?? new CharacterLook { Name = "Jefe" }, BossGear, BossClass);
    }
}
