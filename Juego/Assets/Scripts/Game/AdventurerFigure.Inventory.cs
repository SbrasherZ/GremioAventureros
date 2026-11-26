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
        if (top != null) pieces.Add(top + (gear.TopTuckedIn && legs != null ? GarmentStyles.TuckedSuffix : ""));
        if (legs != null) pieces.Add(legs);
        if (feet != null) pieces.Add(feet);
        return pieces.ToArray();
    }


    // Repaints the Boss's civil clothes from BossGear.Civil on top of the base outfit; empty slots keep defaults.
    public void ShowBossCivil(BossGear gear)
    {
        if (human == null) return;

        // Replicate CreatePlayer's default guild-blue shirt so an equipped Chest garment overrides it cleanly (none under a 3D top).
        var p = paint;
        if (civil == null || !System.Array.Exists(civil, c => c.StartsWith(GarmentStyles.Piece(GearSlot.Chest, GarmentStyles.UniformTop, human.Female))))
        {
            p.Shirt = PlayerShirt;
            if (p.Sleeve.a > 0f) p.Sleeve = PlayerShirt;
        }

        if (gear != null)
        {
            bool Painted(GearItem item, GearSlot slot) =>
                item != null && item.Kind == GearKind.Garment && GarmentStyles.Piece(slot, item.Style, human.Female) == null; // 3D pieces: worn at Build
            var chestItem = gear.Civil[(int)GearSlot.Chest];
            if (Painted(chestItem, GearSlot.Chest))
            {
                var c = GarmentStyles.Color(GearSlot.Chest, chestItem.Style);
                p.Shirt = c;
                p.Nipple = GarmentStyles.Nipple(GearSlot.Chest, chestItem.Style);
                if (paint.Sleeve.a > 0f) p.Sleeve = c;
            }

            var legsItem = gear.Civil[(int)GearSlot.Legs];
            if (Painted(legsItem, GearSlot.Legs))
                p.Pants = GarmentStyles.Color(GearSlot.Legs, legsItem.Style);

            var feetItem = gear.Civil[(int)GearSlot.Feet];
            if (Painted(feetItem, GearSlot.Feet))
                p.Boots = GarmentStyles.Color(GearSlot.Feet, feetItem.Style);

            var handsItem = gear.Civil[(int)GearSlot.Hands];
            if (handsItem != null && handsItem.Kind == GearKind.Garment)
            {
                var c = GarmentStyles.Color(GearSlot.Hands, handsItem.Style);
                p.Gloves = c;
                p.Cuffs = c;
                if (p.CuffFrom <= 0f) p.CuffFrom = BossGloveCuffFrom;
            }
        }

        // The default trousers would hide the stockings: with a pair on and no trousers equipped the legs are bare under them.
        if (gear != null && gear.Civil[(int)GearSlot.Stockings] != null && gear.Civil[(int)GearSlot.Legs] == null)
            p.Pants = Color.clear;
        human.SetOutfit(p);
        ShowBossAccessories(gear);
    }

    // Paints the worn civil stockings and gloves on the skin (under any armour). Nothing worn leaves the body as it was: a
    // short skirt brings its own stockings.
    public void ShowBossAccessories(BossGear gear)
    {
        if (human == null || gear == null) return;
        var pair = gear.Civil[(int)GearSlot.Stockings];
        if (pair != null) human.SetStocking(StockingGear.LookOf(pair, gear.StockingSides));
        var gloves = gear.Civil[(int)GearSlot.Gloves];
        if (gloves != null) human.SetGloves(GloveGear.LookOf(gloves, gear.GloveSides));
    }

    // Rigs the limbs once (as CreateFighter does for strapped shields and fists) and shows the Boss's weapons in hand.
    public void ShowBossHands(Weapon main, Weapon off)
    {
        combatCarry = true;
        if (!bossHandsRigged && !Rigged)
        {
            Rig();
            bossHandsRigged = true;
        }
        Equip(main, off);
        Tick(0f, null, false);
    }
}
