using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// The player's own body, as made in the character creator, and the V key that swaps first person for a camera behind it.
// The camera only moves back in LateUpdate and returns to the eye at the start of the next Update, so every look ray,
// interaction and reach check of the game still runs from the eye.
public partial class GuildBootstrap
{
    const float ThirdPersonDistance = 2.6f; // metres behind the eye
    const float ThirdPersonLift = 0.3f;     // metres above the eye
    const float ThirdPersonWallGap = 0.2f;  // kept between the camera and a wall behind it
    static readonly Vector3 DefaultEyeLocal = new Vector3(0, 0.7f, 0); // as Start places the camera, until the body gives the eye height
    const float PlayerFeetBelowOrigin = 1f; // the CharacterController is 2 m tall, centred on the Jefe's origin
    Vector3 EyeLocal = DefaultEyeLocal;
    readonly ViewBob viewBob = new ViewBob(); // the step bob, added each frame after the walk

    AdventurerFigure playerFigure;
    FirstPersonBody playerBody; // the head camera: the body seen from its eyes (V: the camera behind it instead)
    bool thirdPerson;

    static bool BossHasEquippedArmour(BossGear gear)
    {
        if (gear?.Armour == null) return false;
        for (int i = 0; i < gear.Armour.Length; i++)
            if (gear.Armour[i] != null && gear.Armour[i].Kind == GearKind.Armour) return true;
        return false;
    }

    // The Boss's body as the inventory's combat view, the guild/town walking body (when any armour is equipped), and the arena dress it:
    // every 3D armour set (Plate, Leather, Mail, Crane, Witch/Healer/Archmage, Archer, Mage, Robe, Hat) over uncovered civil clothes.
    internal static AdventurerFigure BuildBossCombatFigure(Transform root, CharacterLook look, BossGear gear, bool hideHelmet = false, AdventurerClass? cls = null)
    {
        var skin = PaletteAt(SkinPalette, look.Get("skin_color"));
        var hair = PaletteAt(HairPalette, look.Get("hair_color"));
        var eyes = PaletteAt(EyePalette, look.Get("eye_color"));
        var held = gear; // its weapons and civil accessories
        gear = ShownGear(gear, look.Female, cls);
        HeavyArmour.PieceFilter = piece =>
        {
            if (hideHelmet && HeavyArmour.IsHelmetPiece(piece)) return false;
            var slot = SlotForArmourPiece(piece);
            return slot.HasValue && IsPlateEquipped(gear, slot.Value);
        };
        var chestItem = gear?.Armour[(int)GearSlot.Chest];
        var chestModel = AdventurerFigure.ModelOf(chestItem, look.Female, cls);
        bool robe = chestModel == AdventurerFigure.ArmourModel.Robe
            && HeavyArmour.CranePiece(chestItem, look.Female, cls) == null
            && HeavyArmour.WitchPieces(chestItem, look.Female, cls).Length == 0
            && HeavyArmour.ArcherPieces(chestItem, look.Female, cls).Length == 0
            && HeavyArmour.MagePieces(chestItem, look.Female, cls).Length == 0;
        bool mageSkirt = chestModel == AdventurerFigure.ArmourModel.MageCommon;
        bool coverLegs = (robe || mageSkirt) && look.Female || (chestItem is { IsDress: true });
        var hat = hideHelmet ? null : ClothHat(gear, look.Female, cls);
        bool SlotCovered(GearSlot slot)
        {
            if (slot == GearSlot.Head && (hideHelmet || hat != null)) return true; // hidden headgear hides the civil hat too
            if (gear == null) return false;
            if (IsPlateEquipped(gear, slot)) return true;
            var item = gear.Armour[(int)slot];
            if (HeavyArmour.CranePiece(item, look.Female, cls) != null) return true;
            if (HeavyArmour.WarriorPieces(item, look.Female, cls).Length > 0) return true;
            if (HeavyArmour.WitchPieces(item, look.Female, cls).Length > 0) return true;
            if (HeavyArmour.ArcherPieces(item, look.Female, cls).Length > 0) return true;
            if (HeavyArmour.MagePieces(item, look.Female, cls).Length > 0) return true;
            if (!(hideHelmet && slot == GearSlot.Head) && HeavyArmour.LeatherPiece(item, look.Female) != null) return true;
            if ((robe || mageSkirt) && slot == GearSlot.Chest) return true;
            if (coverLegs && slot == GearSlot.Legs) return true;
            return false;
        }
        var worn = CranePieces(gear, look.Female, cls);
        worn.AddRange(WarriorPieces(gear, look.Female, cls));
        worn.AddRange(WitchPieces(gear, look.Female, cls));
        worn.AddRange(ArcherPieces(gear, look.Female, cls));
        worn.AddRange(MagePieces(gear, look.Female, cls));
        worn.AddRange(LeatherPieces(gear, look.Female, hideHelmet, coverLegs, cls));
        worn.AddRange(AdventurerFigure.CivilPieces(held, look.Female, slot => !SlotCovered(slot)));
        if (robe) worn.Add(HeavyArmour.RobePieceOf(chestItem.Seed, look.Female));
        if (AdventurerFigure.SkirtUnderPlates(held, look.Female) is string skirt) worn.Add(skirt);
        if (hat != null) worn.Add(HeavyArmour.HatPiece);
        HeavyArmour.CivilPieces = worn.ToArray();
        if (robe) HeavyArmour.SleeveReach = 0.03f;
        try
        {
            var figure = AdventurerFigure.CreatePlayer(root, Attire.Knight, look, skin, hair, eyes, bossClothes: true);
            figure.ShowBossCivil(held, SlotCovered);
            if (hat != null && figure.Armour != null) figure.Armour.DyeHat(hat);
            if (gear != null && figure.Armour != null)
            {
                figure.Armour.DyeCrane(gear.Armour, look.Female, cls);
                figure.Armour.DyeMage(gear.Armour, look.Female, cls);
                if (robe) figure.Armour.DyeRobe(chestItem, look.Female);
                figure.Armour.DyeArcher(gear.Armour, look.Female, cls);
                figure.Armour.DyePrints(gear.Armour, look.Female, cls);
            }
            return figure;
        }
        finally
        {
            HeavyArmour.PieceFilter = null;
            HeavyArmour.CivilPieces = null;
            HeavyArmour.SleeveReach = null;
        }
    }

    static List<string> LeatherPieces(BossGear gear, bool woman, bool hideHelmet, bool coverLegs, AdventurerClass? cls)
    {
        var pieces = new List<string>();
        if (gear == null) return pieces;
        for (int slot = 0; slot < gear.Armour.Length; slot++)
        {
            if (hideHelmet && slot == (int)GearSlot.Head) continue;
            if (coverLegs && slot == (int)GearSlot.Legs) continue;
            if (HeavyArmour.CranePiece(gear.Armour[slot], woman, cls) != null) continue;
            if (HeavyArmour.LeatherPiece(gear.Armour[slot], woman) is string piece) pieces.Add(piece);
        }
        return pieces;
    }

    // A woman brawler's cloth set on the Boss, slot by slot (HeavyArmour.CranePiece).
    static List<string> CranePieces(BossGear gear, bool woman, AdventurerClass? cls)
    {
        var pieces = new List<string>();
        for (int slot = 0; gear != null && slot < gear.Armour.Length; slot++)
            if (HeavyArmour.CranePiece(gear.Armour[slot], woman, cls) is string piece) pieces.Add(piece);
        return pieces;
    }

    // A woman warrior's mail set on the Boss, slot by slot (HeavyArmour.WarriorPieces).
    static List<string> WarriorPieces(BossGear gear, bool woman, AdventurerClass? cls)
    {
        var pieces = new List<string>();
        for (int slot = 0; gear != null && slot < gear.Armour.Length; slot++)
            pieces.AddRange(HeavyArmour.WarriorPieces(gear.Armour[slot], woman, cls));
        return pieces;
    }

    // A woman's Rare witch cloth set on the Boss, slot by slot (HeavyArmour.WitchPieces).
    // A Common mage tunic covers the legs too, so it hides any Legs extra just as AdventurerFigure.DressAs does.
    static List<string> WitchPieces(BossGear gear, bool woman, AdventurerClass? cls)
    {
        var pieces = new List<string>();
        if (gear == null) return pieces;
        bool mageSkirt = AdventurerFigure.ModelOf(gear.Armour[(int)GearSlot.Chest], woman, cls) == AdventurerFigure.ArmourModel.MageCommon;
        for (int slot = 0; slot < gear.Armour.Length; slot++)
        {
            if (mageSkirt && slot == (int)GearSlot.Legs) continue;
            pieces.AddRange(HeavyArmour.WitchPieces(gear.Armour[slot], woman, cls));
        }
        return pieces;
    }

    // A woman Marksman's Common archer cloth set on the Boss, slot by slot (HeavyArmour.ArcherPieces).
    // A Common mage tunic covers the legs too, so it hides any Legs extra just as AdventurerFigure.DressAs does.
    static List<string> ArcherPieces(BossGear gear, bool woman, AdventurerClass? cls)
    {
        var pieces = new List<string>();
        if (gear == null) return pieces;
        bool mageSkirt = AdventurerFigure.ModelOf(gear.Armour[(int)GearSlot.Chest], woman, cls) == AdventurerFigure.ArmourModel.MageCommon;
        for (int slot = 0; slot < gear.Armour.Length; slot++)
        {
            if (mageSkirt && slot == (int)GearSlot.Legs) continue;
            pieces.AddRange(HeavyArmour.ArcherPieces(gear.Armour[slot], woman, cls));
        }
        return pieces;
    }

    // A woman's Common mage cloth set on the Boss, slot by slot (HeavyArmour.MagePieces).
    static List<string> MagePieces(BossGear gear, bool woman, AdventurerClass? cls)
    {
        var pieces = new List<string>();
        for (int slot = 0; gear != null && slot < gear.Armour.Length; slot++)
            pieces.AddRange(HeavyArmour.MagePieces(gear.Armour[slot], woman, cls));
        return pieces;
    }

    // The gear as it is drawn: an empty Legs slot under a dress with no one-piece model shows the dress's legs (HeavyArmour.DressLegs).
    internal static BossGear ShownGear(BossGear gear, bool woman, AdventurerClass? cls)
    {
        var shown = HeavyArmour.ShownArmour(gear?.Armour, woman, cls);
        if (gear == null || shown == gear.Armour) return gear;
        var copy = new BossGear { StockingSides = gear.StockingSides, GloveSides = gear.GloveSides, TopTuckedIn = gear.TopTuckedIn };
        System.Array.Copy(shown, copy.Armour, copy.Armour.Length);
        System.Array.Copy(gear.Civil, copy.Civil, copy.Civil.Length);
        return copy;
    }

    // Not the archer's head piece: that one is her own (HeavyArmour.ArcherPieces).
    static GearItem ClothHat(BossGear gear, bool woman, AdventurerClass? cls) =>
        gear?.Armour[(int)GearSlot.Head] is GearItem piece && AdventurerFigure.ModelOf(piece) == AdventurerFigure.ArmourModel.Hat
            && HeavyArmour.ArcherPieces(piece, woman, cls).Length == 0 ? piece : null;

    // Rebuilt whenever the look changes: on load and when a character is created. No look yet: no body, first person only.
    void SpawnPlayerBody()
    {
        if (inventoryHost) { InventoryHostChanged(); return; } // the arena builds its own body
        if (playerFigure) Destroy(playerFigure.gameObject);
        playerFigure = null;
        playerBody = null;
        EyeLocal = DefaultEyeLocal;
        var look = guild.PlayerLook;
        if (look == null || !player) { thirdPerson = false; return; }
        var root = new GameObject("CuerpoJefe").transform;
        root.SetParent(player.transform, false); // the figure hangs 1 m below its root, as the CharacterController's centre sits
        bossReady = BossGoesOut;
        playerFigure = (bossReady || guild.PlayerGear is { ArmourAtHome: true }) && BossHasEquippedArmour(guild.PlayerGear) // else civil clothes (author, 2026-12-28)
            ? BuildBossCombatFigure(root, look, guild.PlayerGear, inventoryHideHelmet, guild.PlayerClass)
            : AdventurerFigure.CreateBoss(root, look,
                PaletteAt(SkinPalette, look.Get("skin_color")),
                PaletteAt(HairPalette, look.Get("hair_color")),
                PaletteAt(EyePalette, look.Get("eye_color")), guild.PlayerGear);
        playerFigure.FaceWhileWalking = true; // steps sideways and back while facing where the player looks
        playerFigure.Show(true);
        // In the guild and the town the weapons hang put away (author, 2026-11-28); U draws them, and nobody attacks here.
        playerSheath.PutAway();
        playerFigure.WearSheathed(guild.PlayerGear?.MainHand?.Weapon, guild.PlayerGear?.OffHand?.Weapon);
        playerBody = FirstPersonBody.Create(playerFigure, cam, player.transform);
        playerBody.SetActive(!thirdPerson);
        EyeLocal = new Vector3(0, playerBody.EyeHeightAboveFeet - PlayerFeetBelowOrigin, 0);
    }

    // The Boss accepted an outing: he puts his armour on there and then, and takes it off if it is called off.
    bool BossGoesOut => PreparedOuting != null;
    bool bossReady; // as the walking body was last dressed

    void DressBossForOuting()
    {
        if (!playerFigure || bossReady == BossGoesOut || Outing.Current != null) return;
        bool changes = BossHasEquippedArmour(guild.PlayerGear) && !guild.PlayerGear.ArmourAtHome;
        bossReady = BossGoesOut;
        if (!changes) return;
        SpawnPlayerBody();
        Log(bossReady ? Loc.T("Te pones la armadura", "You put your armour on") : Loc.T("Te quitas la armadura", "You take your armour off"));
    }

    // After the civil clothes change in the inventory: the walking body is dressed again at once (3D pieces go on at Build).
    void RefreshPlayerClothes()
    {
        if (playerFigure && guild != null) SpawnPlayerBody();
    }

    readonly Sheath playerSheath = new Sheath();

    // U draws or puts away; the weapons on the body follow what the inventory equips. No attack exists in the guild
    // (Sheath.MayAttack is the rule once one does).
    void PlayerSheath(Keyboard keyboard)
    {
        if (!playerFigure) return;
        Weapon main = guild.PlayerGear?.MainHand?.Weapon, off = guild.PlayerGear?.OffHand?.Weapon;
        if (main != playerFigure.HeldMain || off != playerFigure.HeldOff)
        {
            playerSheath.PutAway();
            playerFigure.WearSheathed(main, off);
        }
        if (keyboard.uKey.wasPressedThisFrame && main != null && !showMainMenu && !showCreator) playerSheath.Toggle();
        playerSheath.Tick(Time.deltaTime);
        playerFigure.SetSheathed(!playerSheath.InHand);
        playerFigure.SheathGesture = playerSheath.Busy ? playerSheath.Progress : -1f;
    }

    void PlayerViewKeys(Keyboard keyboard)
    {
        DressBossForOuting();
        PlayerSheath(keyboard);
        if (!keyboard.vKey.wasPressedThisFrame || !playerFigure) return;
        thirdPerson = !thirdPerson;
        playerBody.SetActive(!thirdPerson);
    }

    void RestoreEyeCamera()
    {
        if (!cam) return;
        cam.localPosition = EyeLocal;
        if (holoMovedCamera)
        {
            cam.localEulerAngles = new Vector3(pitch, 0f, 0f);
            holoMovedCamera = false;
        }
    }

    void LateUpdate()
    {
        if (showMainMenu || showCreator) return;
        if (inventoryPreviewFigure) // breathes and plays the Expresividad stance; faces where the preview turned it
        {
            var t = inventoryPreviewFigure.transform;
            inventoryPreviewFigure.Tick(Time.deltaTime, t.position + t.forward * 2f, false);
        }
        if (!playerFigure || !cam) return;
        if (!thirdPerson) return; // the head camera ticks the body itself (FirstPersonBody)
        if (!TickSeatedThirdPerson()) playerFigure.Tick(Time.deltaTime, player.transform.position + player.transform.forward * 2f, false);
        Vector3 eye = player.transform.TransformPoint(EyeLocal) + Vector3.up * ThirdPersonLift;
        float distance = ThirdPersonDistance;
        // The ray starts inside the player's own capsule, which a raycast does not hit.
        if (Physics.Raycast(eye, -cam.forward, out var hit, ThirdPersonDistance, ~0, QueryTriggerInteraction.Ignore))
            distance = Mathf.Max(0f, hit.distance - ThirdPersonWallGap);
        cam.position = eye - cam.forward * distance;
    }
}
