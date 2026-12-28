using AdventurersGuild.Core;
using UnityEngine;

// Personal equipment preview helpers on AdventurerFigure for the Boss's inventory screen.
public partial class AdventurerFigure : MonoBehaviour
{
    // Matches Tailor.CuffFrom so painted glove cuffs stop at the forearm instead of covering the entire arm.
    const float BossGloveCuffFrom = 0.63f;

    bool bossHandsRigged;

    // The 3D civil garments (GarmentStyles.Piece names) the Boss wears, in the slots shown accepts (null: all): armour rules
    // over civil clothes, so a slot under armour is left out. The top tucked in only over a 3D skirt or trousers.
    // The one lookup of what an armour piece looks like, by weight and slot: the plate kit's pieces, the mage robe, the
    // mage's hat (HeavyArmour.Hat, on casters), an Uncommon or Rare leather set (HeavyArmour.LeatherPiece), a brawler's
    // cloth set (HeavyArmour.CranePiece, only with the class), a woman warrior's mail set (HeavyArmour.WarriorPieces, only with her
    // class), a woman's Rare+ witch cloth set (HeavyArmour.WitchPieces), a woman Marksman's Common/Uncommon archer cloth set
    // (HeavyArmour.ArcherPieces), or Common/Uncommon mage cloth set (HeavyArmour.MagePieces), or nothing yet (the rest of the
    // leather, cloth and mail are only numbers: the clothes show). A new set adds its row here.
    public enum ArmourModel { None, PlateKit, Robe, Hat, LeatherThorn, LeatherFalcon, Crane, Bear, Witch, Archer, MageCommon }

    public static ArmourModel ModelOf(GearItem piece, bool woman = false, AdventurerClass? cls = null) => piece == null || piece.Kind != GearKind.Armour ? ArmourModel.None : piece.Weight switch
    {
        AdventurersGuild.Core.Armour.Plate => ArmourModel.PlateKit,
        AdventurersGuild.Core.Armour.Mail => HeavyArmour.WarriorPieces(piece, woman, cls).Length > 0 ? ArmourModel.Bear : ArmourModel.None,
        AdventurersGuild.Core.Armour.Cloth when HeavyArmour.CranePiece(piece, woman, cls) != null => ArmourModel.Crane,
        AdventurersGuild.Core.Armour.Cloth when HeavyArmour.WitchPieces(piece, woman, cls).Length > 0 => ArmourModel.Witch,
        AdventurersGuild.Core.Armour.Cloth when HeavyArmour.ArcherPieces(piece, woman, cls).Length > 0 => ArmourModel.Archer,
        AdventurersGuild.Core.Armour.Cloth when HeavyArmour.MagePieces(piece, woman, cls).Length > 0 => ArmourModel.MageCommon,
        AdventurersGuild.Core.Armour.Cloth when piece.Slot == GearSlot.Chest => ArmourModel.Robe,
        AdventurersGuild.Core.Armour.Cloth when piece.Slot == GearSlot.Head => ArmourModel.Hat,
        _ => HeavyArmour.LeatherPiece(piece, woman) is string leather ? (leather.Contains("halcon") ? ArmourModel.LeatherFalcon : ArmourModel.LeatherThorn) : ArmourModel.None,
    };

    public static string[] CivilPieces(BossGear gear, bool female, System.Func<GearSlot, bool> shown = null)
    {
        var pieces = new System.Collections.Generic.List<string>();
        if (gear == null) return pieces.ToArray();
        string Of(GearSlot slot)
        {
            var item = gear.Civil[(int)slot];
            return item != null && item.Kind == GearKind.Garment && (shown == null || shown(slot)) ? GarmentStyles.Piece(slot, item.Style, female) : null;
        }
        string top = Of(GearSlot.Chest), legs = Of(GearSlot.Legs), feet = Of(GearSlot.Feet);
        bool tucks = gear.Civil[(int)GearSlot.Chest]?.Style == GarmentStyles.UniformTop; // the only top with a tucked cut
        if (top != null) pieces.Add(top + (tucks && gear.TopTuckedIn && legs != null ? GarmentStyles.TuckedSuffix : ""));
        if (legs != null) pieces.Add(legs);
        if (feet != null) pieces.Add(feet);
        if (Of(GearSlot.Hands) is string hands) pieces.Add(hands);
        if (Of(GearSlot.Head) is string head) pieces.Add(head);
        return pieces.ToArray();
    }


    // The knight's skirt worn as a civil garment goes on under the plates' tassets too (armour covers any other), or null.
    public static string SkirtUnderPlates(BossGear gear, bool female) =>
        female && gear != null && ModelOf(gear.Armour[(int)GearSlot.Legs]) == ArmourModel.PlateKit && gear.Civil[(int)GearSlot.Legs] is { Kind: GearKind.Garment, Style: GarmentStyles.KnightSkirt }
            ? HeavyArmour.KnightSkirtPiece : null;

    // Paints the Boss's civil clothes from BossGear.Civil; an empty slot shows nothing (down to the underwear). 3D pieces
    // are worn at Build and leave their painted zone clear; slots covered by 3D armour also stay clear.
    public void ShowBossCivil(BossGear gear, System.Func<GearSlot, bool> slotCovered = null)
    {
        if (human == null) return;

        var p = paint;
        p.Shirt = p.Sleeve = p.Pants = p.Boots = p.Gloves = p.Cuffs = Color.clear;
        p.Nipple = 0f;

        if (gear != null)
        {
            GearItem Painted(GearSlot slot)
            {
                if (slotCovered != null && slotCovered(slot)) return null;
                var item = gear.Civil[(int)slot];
                return item != null && item.Kind == GearKind.Garment && GarmentStyles.Piece(slot, item.Style, human.Female) == null ? item : null;
            }
            var chest = Painted(GearSlot.Chest);
            if (chest != null)
            {
                p.Shirt = p.Sleeve = GarmentStyles.Color(GearSlot.Chest, chest.Style);
                p.Nipple = GarmentStyles.Nipple(GearSlot.Chest, chest.Style);
            }

            var legs = Painted(GearSlot.Legs);
            if (legs != null) p.Pants = GarmentStyles.Color(GearSlot.Legs, legs.Style);

            var feet = Painted(GearSlot.Feet);
            if (feet != null) p.Boots = GarmentStyles.Color(GearSlot.Feet, feet.Style);

            var hands = Painted(GearSlot.Hands);
            if (hands != null)
            {
                p.Gloves = p.Cuffs = GarmentStyles.Color(GearSlot.Hands, hands.Style);
                if (p.CuffFrom <= 0f) p.CuffFrom = BossGloveCuffFrom;
            }
        }

        // The painted sleeves would cover the gloves and leave their top band floating: they end where the gloves begin.
        var gloves = slotCovered != null && slotCovered(GearSlot.Hands) ? null : gear?.Civil[(int)GearSlot.Gloves];
        if (gloves != null) p.SleeveTo = Mathf.Min(p.SleeveTo, GloveGear.LookOf(gloves, gear.GloveSides).From);
        human.SetOutfit(p);
        ShowBossAccessories(gear, skipGloves: slotCovered != null && slotCovered(GearSlot.Hands));
    }

    // Paints the worn civil stockings and gloves on the skin (under any armour). Nothing worn leaves the body as it was: a
    // short skirt brings its own stockings.
    public void ShowBossAccessories(BossGear gear, bool skipGloves = false)
    {
        if (human == null || gear == null) return;
        var pair = gear.Civil[(int)GearSlot.Stockings];
        if (pair != null) human.SetStocking(StockingGear.LookOf(pair, gear.StockingSides));
        var gloves = skipGloves ? null : gear.Civil[(int)GearSlot.Gloves];
        if (gloves != null) human.SetGloves(GloveGear.LookOf(gloves, gear.GloveSides));
        DyeWorkClothes(gear.Civil);
    }

    // The 3D work clothes wear maps of their own colour: dyed to the garment's, with its seed's details.
    void DyeWorkClothes(GearItem[] garments)
    {
        var worn = human.GetComponent<HeavyArmour>();
        if (worn == null) return;
        foreach (var slot in new[] { GearSlot.Chest, GearSlot.Legs, GearSlot.Feet, GearSlot.Hands, GearSlot.Head })
        {
            var item = garments[(int)slot];
            if (item == null || item.Kind != GearKind.Garment) continue;
            if (slot == GearSlot.Legs && item.Style == GarmentStyles.KnightSkirt) worn.DyeKnightSkirt(item.Seed);
            foreach (var part in GarmentStyles.Parts(item, human.Female)) worn.Dye(part);
        }
    }

    // Rigs the limbs once (as CreateFighter does for strapped shields and fists) and shows the Boss's weapons in hand.
    // combatStance=false keeps weapons held at rest (pointing down in the inventory preview instead of poking toward the camera).
    public void ShowBossHands(Weapon main, Weapon off, bool offTorch = false, bool combatStance = true)
    {
        combatCarry = combatStance;
        sheathed = false;
        bossHands = true;
        if (!bossHandsRigged && !Rigged)
        {
            Rig();
            bossHandsRigged = true;
        }
        Equip(main, off);
        if (offTorch && off == null) HoldTorch(lit: false);
        // The first-person rig holds every weapon in the fists, also those this figure slings on its back or sets on its palm.
        bool twoHanded = combatStance && main != null && off == null && main.Hands == Handedness.TwoHanded;
        for (int i = 0; i < 2 && human != null; i++)
        {
            var inHand = i == 0 || twoHanded ? main : off;
            if (inHand != null && inHand.Family != WeaponFamily.Gauntlets) CurlFist(i, true, WeaponModel.GripOf(inHand));
        }
        if (offTorch && off == null && human != null) CurlFist(1, true, new WeaponModel.Grip(Vector3.zero, ThinGripRadius));
        // A bow is in the left hand there; the right one closes on the string, not on a handle that is not in it.
        if (combatStance && human != null && main != null && main.Family == WeaponFamily.Bow) CurlFist(0, true, new WeaponModel.Grip(Vector3.zero, ThinGripRadius));
        Tick(0f, null, false);
    }
}
