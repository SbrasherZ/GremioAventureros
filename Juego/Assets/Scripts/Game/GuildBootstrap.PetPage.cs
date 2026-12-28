using AdventurersGuild.Core;
using UnityEngine;

// The "Mascota" page: the guild's pet, its bond and what it gives, and the others that can be adopted. The "Clan" page: clans are
// designed (docs/borradores/clanes.md) and not in the game; it says so.
public partial class GuildBootstrap
{
    GuildPetKind petPick;

    // The one on the stage: the chosen, else the guild's own, else the first.
    GuildPetKind PetOnShow => petPick != GuildPetKind.None ? petPick : guild.ActivePet != GuildPetKind.None ? guild.ActivePet : GuildPetRules.All[0].Kind;

    void DrawPetPage(Rect page)
    {
        var spec = GuildPetRules.SpecOf(PetOnShow);
        bool mine = guild.ActivePet == spec.Kind;
        ColorUtility.TryParseHtmlString(GuildPetRules.TierHex(spec.Tier), out var tint);

        float left = HudKit.Px(430f), y;
        InventoryPreviewDraw(new Rect(page.x, page.y, left, HudKit.Px(300f)), buttons: false);
        y = page.y + HudKit.Px(310f);
        HudKit.Fit(new Rect(page.x, y, left, HudKit.Px(30f)), Loc.T(spec.NameEs, spec.NameEn), 22f, HudKit.White, big: true);
        y += HudKit.Px(31f);
        HudKit.Text(new Rect(page.x, y, left, HudKit.Px(20f)), GuildPetRules.TierLabel(spec.Tier, Loc.IsEnglish), 14.5f, tint);
        y += HudKit.Px(25f);
        y = HudKit.Note(page.x, y, left, spec.Aura(Loc.IsEnglish), HudKit.White, 14.5f) + HudKit.Px(4f);
        if (mine)
        {
            HudKit.Text(new Rect(page.x, y, left, HudKit.Px(24f)), Loc.T($"Vínculo {guild.PetBond} de {GuildPetRules.MaxBond}", $"Bond {guild.PetBond} of {GuildPetRules.MaxBond}"), 16f, HudKit.Pale, big: true);
            HudKit.Note(page.x, y + HudKit.Px(26f), left, Loc.T($"Acaríciala en el salón con E: +{GuildPetRules.BondPerPet} de vínculo y +{GuildPetRules.PetHappinessGain} de ánimo a todos.", $"Pet it in the hall with E: +{GuildPetRules.BondPerPet} bond and +{GuildPetRules.PetHappinessGain} mood for all."));
        }
        else
        {
            string no = !BossRole ? Loc.T("La adopta el Jefe", "The Boss adopts it") : inventoryHost ? Loc.T("Se adopta en el gremio", "Adopted at the guild")
                : guild.Reputation < spec.MinReputation ? Loc.T($"Pide {spec.MinReputation} de reputación; hay {guild.Reputation}", $"Needs {spec.MinReputation} reputation; you have {guild.Reputation}")
                : guild.Copper < spec.CostCopper ? Loc.T($"En la caja del gremio hay {Currency.Format(guild.Copper)}", $"The guild has {Currency.Format(guild.Copper)}")
                : guild.ActivePet != GuildPetKind.None ? Loc.T("Reemplaza a la que tienen: hay una a la vez", "Replaces the one you have: one at a time") : Loc.T("Paga la caja del gremio", "The guild pays");
            bool can = BossRole && !inventoryHost && GuildPetRules.CanAdopt(guild, spec.Kind);
            if (HudKit.Button(new Rect(page.x + HudKit.Px(6f), y, HudKit.Px(250f), HudKit.Px(36f)), Loc.T($"Adoptar · {Currency.Format(spec.CostCopper)}", $"Adopt · {Currency.Format(spec.CostCopper)}"), HudKit.Look.Gold, can)
                && GuildPetRules.TryAdopt(guild, spec.Kind))
            {
                GuildSfx.PlayGachaChime(spec.Tier);
                Save();
            }
            HudKit.Note(page.x, y + HudKit.Px(43f), left, no);
        }

        // All of them.
        float x = page.x + left + HudKit.Px(26f), w = page.xMax - x, gap = HudKit.Px(8f);
        int count = GuildPetRules.All.Count;
        float h = (page.height - gap * (count - 1)) / count;
        for (int i = 0; i < count; i++)
        {
            var pet = GuildPetRules.All[i];
            var r = new Rect(x, page.y + i * (h + gap), w, h);
            if (HudKit.Pick(r, pet.Kind == spec.Kind)) petPick = pet.Kind;
            ColorUtility.TryParseHtmlString(GuildPetRules.TierHex(pet.Tier), out var c);
            HudKit.Fill(new Rect(r.x, r.y, HudKit.Px(3f), r.height), c);
            float right = HudKit.Px(150f);
            HudKit.Fit(new Rect(r.x + HudKit.Px(16f), r.y + HudKit.Px(2f), w - right - HudKit.Px(20f), h * 0.52f), Loc.T(pet.NameEs, pet.NameEn), 15.5f, HudKit.White, big: true);
            HudKit.Fit(new Rect(r.x + HudKit.Px(16f), r.y + h * 0.5f, w - right - HudKit.Px(20f), h * 0.46f), pet.Aura(Loc.IsEnglish), 12f, HudKit.Dim);
            bool own = guild.ActivePet == pet.Kind;
            bool low = guild.Reputation < pet.MinReputation;
            HudKit.Fit(new Rect(r.xMax - right, r.y, right - HudKit.Px(14f), low && !own ? h * 0.56f : h), own ? Loc.T("Con ustedes", "With you") : Currency.Format(pet.CostCopper), 15f, own ? HudKit.Good : HudKit.Pale, big: true, anchor: TextAnchor.MiddleRight);
            if (low && !own) HudKit.Fit(new Rect(r.xMax - right, r.y + h * 0.5f, right - HudKit.Px(14f), h * 0.46f), Loc.T($"reputación {pet.MinReputation}", $"reputation {pet.MinReputation}"), 12f, HudKit.Danger, anchor: TextAnchor.MiddleRight);
        }
    }

    void DrawClanPage(Rect page)
    {
        float w = HudKit.Px(720f), x = page.center.x - w * 0.5f, y = page.y + HudKit.Px(26f);
        HudKit.Text(new Rect(x, y, w, HudKit.Px(40f)), Loc.T("Los clanes todavía no están en el juego", "Clans are not in the game yet"), 25f, HudKit.Pale, big: true, anchor: TextAnchor.MiddleCenter);
        y += HudKit.Px(52f);
        HudKit.Text(new Rect(x, y, w, HudKit.Px(24f)), Loc.T("Así van a ser:", "This is how they will be:"), 15f, HudKit.Dim, anchor: TextAnchor.MiddleCenter);
        y += HudKit.Px(38f);
        void Row(string title, string text)
        {
            var r = new Rect(x, y, w, HudKit.Px(62f));
            HudKit.Card(r);
            HudKit.Fit(new Rect(r.x + HudKit.Px(18f), r.y, HudKit.Px(150f), r.height), title, 17f, HudKit.White, big: true);
            HudKit.Text(new Rect(r.x + HudKit.Px(182f), r.y, r.width - HudKit.Px(198f), r.height), text, 14f, HudKit.Dim, wrap: true);
            y += r.height + HudKit.Px(9f);
        }
        Row(Loc.T("Fundarlo", "Found one"), Loc.T("Cuatro aventureros, un nombre y un escudo propio. El Jefe lo aprueba y cobra la inscripción.", "Four adventurers, a name and a crest of its own. The Boss approves it and takes the fee."));
        Row(Loc.T("Crecer", "Grow"), Loc.T("Sube de nivel con las salidas en grupo: más plazas, mesa propia y misiones de clan.", "It levels with outings together: more places, a table of its own and clan missions."));
        Row(Loc.T("Bendiciones", "Blessings"), Loc.T("Ayudas de un día para todos sus miembros.", "A day's help for all its members."));
        Row(Loc.T("Base", "Base"), Loc.T("Una casa en el pueblo, sobre cuatro parcelas juntas.", "A house in town, on four plots together."));
    }
}
