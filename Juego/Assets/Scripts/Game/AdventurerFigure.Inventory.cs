using AdventurersGuild.Core;
using UnityEngine;

// Personal equipment preview helpers on AdventurerFigure for the Boss's inventory screen.
public partial class AdventurerFigure : MonoBehaviour
{
    // Matches Tailor.CuffFrom so painted glove cuffs stop at the forearm instead of covering the entire arm.
    const float BossGloveCuffFrom = 0.63f;

    bool bossHandsRigged;

    // Repaints the Boss's civil clothes from BossGear.Civil on top of the base outfit; empty slots keep defaults.
    public void ShowBossCivil(BossGear gear)
    {
        if (human == null) return;

        // Replicate CreatePlayer's default guild-blue shirt so an equipped Chest garment overrides it cleanly.
        var p = paint;
        p.Shirt = PlayerShirt;
        if (p.Sleeve.a > 0f) p.Sleeve = PlayerShirt;

        if (gear != null)
        {
            var chestItem = gear.Civil[(int)GearSlot.Chest];
            if (chestItem != null && chestItem.Kind == GearKind.Garment)
            {
                var c = GarmentStyles.Color(GearSlot.Chest, chestItem.Style);
                p.Shirt = c;
                p.Nipple = GarmentStyles.Nipple(GearSlot.Chest, chestItem.Style);
                if (paint.Sleeve.a > 0f) p.Sleeve = c;
            }

            var legsItem = gear.Civil[(int)GearSlot.Legs];
            if (legsItem != null && legsItem.Kind == GearKind.Garment)
                p.Pants = GarmentStyles.Color(GearSlot.Legs, legsItem.Style);

            var feetItem = gear.Civil[(int)GearSlot.Feet];
            if (feetItem != null && feetItem.Kind == GearKind.Garment)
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
        ShowBossStockings(gear);
    }

    // Paints the worn civil stockings on the skin (under any armour). Nothing worn leaves the body as it was: a short
    // skirt brings its own stockings.
    public void ShowBossStockings(BossGear gear)
    {
        var pair = gear?.Civil[(int)GearSlot.Stockings];
        if (human != null && pair != null)
            human.SetStocking(StockingGear.LookOf(pair, gear.StockingSides));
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
