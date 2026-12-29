using AdventurersGuild.Core;
using UnityEngine;

// The advisor's tutorial in English. The Spanish lines live beside their drawing code in GuildBootstrap.Tutorial.cs: keep both in step.
public partial class GuildBootstrap
{
    string[] TutorialLinesEn(TutorialStep step)
    {
        string advisor = KingdomAdvisors.For(guild.Kingdom).Name;
        string guildName = string.IsNullOrWhiteSpace(guild.Name) ? Guild.DefaultGuildName : guild.Name;
        string realm = Kingdoms.IsPlayable(guild.Kingdom) ? $"in {(guild.Kingdom == KingdomId.Ondar ? "the " : "")}{KingdomName(Kingdoms.Of(guild.Kingdom))}" : "in these lands";
        switch (step)
        {
            case TutorialStep.Welcome:
                return new[]
                {
                    $"Welcome to Ervalia. I am {advisor}, Crown advisor {realm}. You have just crossed the summoning circle from another world.",
                    $"Your new hall, «{guildName}», is empty. Three things are needed to open it, all free under B → Functional: the Contract Board hung on a wall, the Counter (contracts on the left, shop on the right) and your Guildmaster's Desk and Chair.",
                    "With no Board or Counter, the adventurers wait in the hall and take no contracts. But first, your class: go to the crystal.",
                };

            case TutorialStep.BossDesk:
                return new[]
                {
                    "Perfect: you have your class, and your first weapon is in your inventory (Tab). Now I will show you where the guild is run.",
                    "From your desk you see your adventurers, the money, the mail, the guild's purchases and the town with its wall. Sit in the chair with E, then press E again to open the Guildmaster's office.",
                };

            case TutorialStep.BuildMode:
                return new[]
                {
                    "Place the Board and the Counter if you have not yet. In the shop you put up for sale what the storeroom holds; the slots are few, and grow as you upgrade the counter from your office.",
                    "Later on, buy the stations and use them with E: Runic Anvil to forge, Kitchen Hearth to cook, Alchemy Table, Tailor's Table to sew your clothes and Auction Podium. Press B to build and H for the furniture guide.",
                };

            case TutorialStep.StartingGold:
                return new[]
                {
                    $"You know your office and how to furnish the hall. All that is missing is the money to set «{guildName}» in motion.",
                    $"The Crown asked me to hand you 5 silver ({Currency.Format(Guild.StartingCopper)}) for the guild's till. Spend it well: it pays for upgrades, receptionists and whatever you buy from the adventurers. Your own things you pay with your own money, which you see in the inventory (Tab).",
                    "Mind your hunger and thirst: thirst lowers your stamina; hunger, your strength and mana. To craft things, learn a trade from its book: order it in your office, under Purchases, and when it arrives take it from the storeroom or put it up for sale at the counter. Each trade has its own minigame: hard at first, easier with every level.",
                };

            case TutorialStep.NpcTutorial when guild.StreamerMode:
                return new[]
                {
                    "Listen! The circle has woken up, but this guild does not fill with strangers: it fills with the people of your world who are watching you.",
                    "Connect your channel under Pause → Options → Stream (Twitch or Kick). They come in by typing !unirse and a class, for example «!unirse guerrero».",
                    "Press F4 to show them the commands. What the guild answers appears in the panel at the bottom left.",
                    "Few viewers? Come to the summoning circle and press E to bring in someone reborn. Tables and the guild's rank make more room.",
                    "For dungeons they form a party in front of the counter and wait for your permission (E). To go out yourself, choose a contract at the board or with O and walk through the gate. Do not leave dungeons abandoned: sooner or later they send a horde to the town.",
                    "Keys for the stream: F1 help · F4 commands · F6 stream panel · F7 auctions (!pujar) and tournaments (!torneo) · F8 adventurer plate. Good luck, Guildmaster!",
                };

            case TutorialStep.NpcTutorial:
                return new[]
                {
                    "Listen! The circle has woken up and the first adventurers are arriving. Each will verify their class at the crystal and then stop by the contract board.",
                    "Simple errands they take on their own, but for dungeons they form a party in front of the counter and wait for your permission: walk up to the counter and press E to approve or refuse.",
                    "If you want to go out yourself to fight, mine or chop, choose a contract at the board or with O and walk through the gate: your armour goes on when you accept. Chopping takes an axe, also ordered under Purchases, and the town's trees are not to be touched. Once the dungeon is clear, leave with L whenever you like.",
                    "Talk to your people (T): every day they tell you something about themselves. And do not leave dungeons abandoned: sooner or later they send a horde to the town. You can defend the gate yourself or leave it to them.",
                    "Keys worth remembering: Tab your character · B build · O contracts · F3 licences and defence · F10 titles · F1 help with all the rest. Good luck with your guild, Guildmaster!",
                };

            default:
                return System.Array.Empty<string>();
        }
    }

    static string TutorialNextButtonEn(TutorialStep step) => step switch
    {
        TutorialStep.Welcome => "To the crystal",
        TutorialStep.BossDesk or TutorialStep.BuildMode => "Understood",
        TutorialStep.StartingGold => "Take the 5 silver",
        TutorialStep.NpcTutorial => "Begin",
        _ => "Next",
    };

    // The hint of the steps the player acts out; the marker is the Spanish one, already with its distance.
    (string title, string body) TutorialHintEn(TutorialStep step)
    {
        const string Skip = " (Esc → Skip tutorial)";
        string title(string what) => $"[ Tutorial · Step {TutorialStepNumber(step)}/{TutorialTotalSteps} ] {what}";
        return step switch
        {
            TutorialStep.ClassCrystal => (title("Verify your class"), GuildHall.HasCrystalPlaced
                ? (building ? "Press B to stop building. " : "") + "Walk up to the Vocation Crystal, in front of the circle, and press E to choose your class." + Skip
                : "Press B → Functional and place the Vocation Crystal (free) wherever you like; then press E at it. (H: furniture guide)"),
            TutorialStep.BossDesk => (title("Open the Guildmaster's office"), GuildHall.HasBossChairPlaced
                ? (building ? "Press B to stop building. " : "") + "Go to your desk, sit in the Guildmaster's Chair (E) and press E again." + Skip
                : "Press B → Functional and place the Guildmaster's Desk and Chair (free) wherever you prefer." + Skip),
            _ => (title("Try build mode"), building && guild.Tutorial.BuildModeOpened
                ? "Good. Browse the catalogue with the wheel or 1–4 and press B again to close build mode."
                : "Press B to open build mode (you do not need to spend anything yet)." + Skip),
        };
    }
}
