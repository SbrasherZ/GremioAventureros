using System;
using System.Collections.Generic;
using System.Text;
using AdventurersGuild.Core;

// English RPG player-facing strings backing DisplayText when GameSettings.IsEnglish is enabled.
public static partial class DisplayText
{
    static readonly string[] RarityNamesEn = { "Common", "Uncommon", "Rare", "Epic", "Legendary", "Mythic" };
    static readonly string[] ResultNamesEn = { "Success", "Failure", "Defeat", "Partial" };
    static readonly string[] BuildingNamesEn = { "Notice Desk", "Quest Board", "Appraisal Crystal", "Tavern", "Display Case", "Guild Supply Counter" };
    static readonly string[] DifficultyNamesEn = { "low", "moderate", "high" };
    static readonly string[] SeasonNamesEn = { "Spring", "Summer", "Autumn", "Winter" };
    static readonly string[] ContractKindNamesEn = { "Dungeon", "Errand", "Ascension", "Gathering" };
    static readonly string[] ErrandDistanceNamesEn = { "near", "mid-range", "far" };
    static readonly string[] WeatherNamesEn = { "clear", "overcast", "storm clouds", "rain", "thunderstorm" };
    static readonly string[] WeekdayNamesEn = { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday" };
    static readonly string[] ClassNamesEn = { "Warrior", "Knight", "Brawler", "Thief", "Marksman", "Sorcerer", "Warlock", "Healer" };
    static readonly string[] GatherJobNamesEn = { "Miner", "Woodcutter", "Skinner", "Herbalist", "Farmer", "Hunter", "Fisher" };
    static readonly string[] MainJobNamesEn = { "Blacksmith", "Tanner", "Tailor", "Cook", "Carpenter", "Alchemist", "Builder", "Appraiser" };

    static readonly string[] TypeNamesEn =
    {
        "Shortsword", "Greatsword", "Sabre", "Longsword",
        "Katana", "Rapier", "Dagger",
        "Axe", "Greataxe", "Mace", "Greatmace",
        "Warhammer", "Maul", "Spear", "Halberd",
        "Shortbow", "Longbow", "Recurve Bow",
        "Crossbow", "Heavy Crossbow", "Quarterstaff", "Staff",
        "Wand", "Totem", "Skull Focus", "Sceptre", "Reliquary",
        "Buckler", "Heater Shield", "Pavise",
        "Knuckles", "Cestus", "Claws",
        "Repeating Crossbow", "Grimoire", "Orb",
    };

    static readonly string[] FamilyNamesEn =
    {
        "Sword", "Katana", "Rapier", "Dagger", "Axe", "Mace & Hammer", "Polearm", "Bow", "Crossbow", "Staff", "Wand",
        "Dark Focus", "Holy Symbol", "Shield", "Fists", "Repeating Crossbow", "Grimoire", "Orb",
    };
    static readonly string[] HandsNamesEn = { "one-handed", "two-handed", "off-hand" };
    static readonly string[] DamageKindNamesEn = { "slashing", "piercing", "blunt", "magic" };
    static readonly string[] StatNamesEn = { "Strength", "Dexterity", "Intelligence", "Wisdom", "Constitution", "Charisma", "Luck" };
    static readonly string[] MaterialNamesEn = { "Iron", "Steel", "Mithril", "Orichalcum", "Moonsteel", "Adamantite" };
    static readonly string[] EffectNamesEn =
        { "Fire Damage", "Frost Damage", "Lightning Damage", "Life Steal", "Critical Chance", "Attack Speed", "Armour Penetration", "Undead Damage" };
    static readonly string[] EffectPrefixesEn =
        { "Blazing", "Frostbitten", "Stormforged", "Vampiric", "Executioner's", "Gale-Swift", "Piercing", "Hallowed" };
    static readonly string[] PassiveNamesEn = { "Bloodlust", "Eternal Edge", "Hero's Blessing", "Second Wind" };
    static readonly string[] ActiveNamesEn = { "Rift Slash", "Flamebrand", "Heaven's Judgement", "Shadowstep" };

    static readonly string[] ClassWeaponLinesEn =
    {
        "Melee: swords, greatswords, daggers, axes, maces, hammers, polearms, and shields",
        "Sword & shield (also maces or spears)",
        "Fist weapons",
        "Daggers (also rapiers)",
        "Bows (also crossbows)",
        "Staves (also wands, grimoires, or orbs)",
        "Dark foci (also staves, grimoires, ritual daggers, or orbs)",
        "Holy symbols (also staves, orbs, or maces)",
    };

    static readonly string[] ClassRoleLinesEn =
    {
        "Frontline melee bruiser: cleaves packs and hits hard. Uses stamina.",
        "The vanguard wall: holds aggro, guards the party, and stuns foes. Uses stamina.",
        "Dashes in, interrupts enemy swings, and slips back out. Builds ki on hit.",
        "Picks off targets with stealth and backstabs. Uses stamina.",
        "Steady ranged pressure and kiting. Uses stamina.",
        "Area spellcaster: high burst, fragile, slow casts. Uses mana.",
        "Attrition caster: curses, poisons, and drains life. Uses mana.",
        "Party lifeline: heals wounds and cleanses ailments. Uses mana.",
    };

    static readonly string[] ClassAboutLinesEn =
    {
        "Warriors master almost every melee weapon, charging straight into the fray—built heavy and crushing, or light and relentless.",
        "Knights anchor the line, drawing enemy attention behind a raised shield so the rest of the party can strike safely.",
        "Brawlers fight bare-knuckled, building ki with quick flurries and spending it on techniques that shut enemies down.",
        "Thieves wait for the right opening, slip into stealth, and punish exposed backs. Nimble, though fragile if cornered.",
        "Marksmen control the battlefield from range with bow or crossbow, dropping targets before they close the gap.",
        "Sorcerers command raw arcane force—devastating against groups, though fragile and bound to deliberate cast times.",
        "Warlocks deal in curses, blight, and life-draining pacts, even paying in their own blood for forbidden power.",
        "Healers keep the squad standing, mending wounds, purging curses, and smiting with radiant light when pressed.",
    };

    static string SkillBlurbEn(SkillRecipe r) => r.Id switch
    {
        "wide_slash" => "Wide cleaving sweep hitting everything in front of you.",
        "shoulder_charge" => "Bull-rush forward, shoving foes back.",
        "war_cry" => "Temporarily boosts your attack damage and speed.",
        "breaker" => "Slow, crushing overhead strike.",
        "steel_whirl" => "Two spinning slashes hitting all enemies around you.",
        "challenge" => "Forces nearby enemies to focus their attacks on you.",
        "iron_stance" => "Braces your guard, reducing incoming damage for a few seconds.",
        "shield_slam" => "Charge with your shield to shove and stun targets.",
        "iron_stomp" => "Heavy stomp that damages, knocks back, and stuns nearby foes.",
        "shield_riposte" => "Time an incoming blow to counter-strike and stun.",
        "knuckle_burst" => "Three rapid, cost-free strikes that build ki.",
        "fleeting_step" => "Phase forward unharmed and follow up with faster strikes.",
        "rift_palm" => "Thunderous palm strike that blasts an enemy away.",
        "low_sweep" => "Spinning leg sweep that damages and slows foes around you.",
        "fist_path" => "Driving punch in a line, knocking back every foe caught inside.",
        "double_stab" => "Two quick thrusts—deadlier from behind.",
        "thrown_dagger" => "Hurls a concealed dagger at range.",
        "smoke_veil" => "Vault back into stealth with a burst of speed.",
        "advantage_leap" => "Blink behind your target and strike from their blind spot.",
        "ambush" => "Your deadliest strike—brutal damage when landed from behind.",
        "volley_burst" => "Fires three rapid arrows in one burst.",
        "arrow_fan" => "Looses a wide spread of arrows at close range.",
        "twin_bolts" => "Fires two homing bolts that track the target.",
        "fall_back" => "Leap backward while firing on the move.",
        "feather_downpour" => "Calls down a hail of arrows over a target area.",
        "magic_darts" => "Launches three seeking darts of raw mana.",
        "mage_barrier" => "Weaves a mana shield that absorbs all damage until broken.",
        "focus_spark" => "Fires a bolt of your focus's element, applying its status effect.",
        "arcane_orb" => "Channels a delayed arcane detonation on the target ground.",
        "mana_beam" => "Sweeping beam of mana piercing everyone in a line.",
        "soothing_touch" => "Mends an ally's wounds—or your own.",
        "dawn_spark" => "Hurls a radiant bolt of light from range.",
        "protective_barrier" => "Shields an ally or yourself, absorbing all damage until broken.",
        "relief_circle" => "Consecrated ring that heals allies inside and cleanses one ailment.",
        "swift_succour" => "Instant heavy heal for life-or-death moments.",
        "umbral_bolt" => "Fires a homing bolt of dark energy.",
        "dusk_mark" => "Inflicts a weakening curse on the target.",
        "vital_sip" => "Damages a foe and drains their health into yours.",
        "penumbra_pool" => "Pools shadow on the ground that damages, slows, and poisons.",
        "blood_price" => "Pay your own health to unleash a crushing, cursing blow.",
        _ => "",
    };

    static readonly string[] RoomKindNamesEn = { "Entrance", "Combat", "Safe Room", "Treasure", "Boss", "Core" };
    static readonly string[] GuildRoomKindNamesEn =
    {
        "Reception", "Classroom", "GuildMaster's Office", "Private Quarters", "Storeroom",
        "Dining Hall", "Kitchen", "Inn", "Smithy", "Shop", "Stables",
    };

    static readonly string[] CrestFigureNamesEn =
    {
        "Lion", "Griffin", "Wyvern", "Dragon Head", "Wolf", "Bear", "Crowned Eagle", "Stag", "Raven", "Owl", "Unicorn",
        "Pegasus", "Rooster", "Sea Serpent", "Castle", "Tower", "Crown", "Sword", "Crossed Swords", "Winged Sword",
        "Crossed Axes", "Hammer", "Bow", "Helm", "Gauntlet", "Chalice", "Key", "Oak", "Fleur-de-lis", "Rose", "Sun", "Moon",
        "Star", "Compass Rose", "Flame", "Skull", "Anvil", "Anchor", "Wheat Sheaf", "Harp", "Book & Quill", "Wings",
        "Bull", "Boar", "Cat", "Tiger", "Cobra", "Tortoise", "Koi", "Spider", "Scorpion", "Bat", "Phoenix", "Hydra", "Cerberus",
        "Kraken", "Minotaur", "Medusa", "Chimera", "Basilisk", "Eastern Dragon", "Coiled Dragon", "Nine-Tailed Fox", "Oni",
        "Siren", "Golem", "Summoning Circle", "Portal", "Slime", "Core Crystal", "Adventurer Tag", "Contract Scroll",
        "Potion", "Mage Hat", "Grimoire", "Sword in the Stone", "Mimic", "Demon King's Crown", "Fairy", "Gem", "Fire Rune",
        "Tide Rune", "Wind Rune", "Stone Rune", "Star Rune", "Threshold Rune", "All-Seeing Eye", "Knotwork",
        "Ouroboros", "Twin Spirits", "Elemental Triad", "Runic Tree", "Trident", "Scythe", "Buckler", "Lantern", "Lotus",
        "Mountain", "Mushroom", "Laurel",
    };
    static readonly string[] CrestGroupNamesEn = { "Beasts", "Mythical", "Arms & Trades", "Isekai", "Runes", "Symbols", "Nature", "Buildings" };

    static readonly string[] PlanProblemNamesEn =
    {
        "",
        "Room extends outside the guild plot",
        "Room must be at least 3 × 3 m",
        "Room overlaps another room",
        "Must share at least 2 m of wall with an adjacent room",
        "Private Quarters can only connect to the GuildMaster's Office",
        "A Reception hall already exists",
        "Room not found",
        "Only one wall edge can move at a time",
        "This change would leave a doorway without a wall",
        "Moved rooms must keep their dimensions",
        "Reception cannot be moved or removed",
        "This change would isolate other rooms from the entrance",
        "Reception's south wall needs clearance for the entrance",
        "This room would block the guild entrance",
    };

    static readonly string[] SpeciesNamesEn = { "Slime", "Goblin", "Wolf", "Hobgoblin Chieftain", "Deer", "Boar", "Rabbit", "Bighorn", "Bear", "Skeleton", "Zombie", "Specter" };
    static readonly string[] TraitAdjectivesEn = { "", "nimble", "armoured", "craven", "brutal" };
    static readonly string[] ElementNamesEn = { "", "Flame", "Frost", "Storm", "Venom", "Radiant", "Shadow" };
    static readonly string[] CarriedNamesEn = { "", "Club", "Spear", "Daggers", "Bow", "" };
    static readonly string[] StatusNamesEn = { "Burn", "Poison", "Bleed", "Chill", "Shock", "Slow", "Curse" };
    static readonly string[] LessonsEn =
    {
        "strike and step back; read long wind-ups",
        "footwork matters—don't get flanked; guard and parry",
        "dodge on timing; watch both flanks",
        "break guards with heavy hits or backstabs; watch the red tell",
        "stalk quietly and strike before it bolts",
        "once wounded, it charges tusk-first",
        "fast, skittish prey—creep through tall grass",
        "roams the meadow in herds and bolts at danger",
        "a solitary giant—when it rears up on two legs, dodge clear",
        "quick undead blade; parry its lunge or strike with light",
        "slow relentless corpse; keep your distance and burn it",
        "floating wraith; purge its curse with light",
    };

    static readonly string[] WeightNamesEn = { "Light", "Medium", "Heavy" };
    static readonly string[] ShoveNamesEn = { "unmoved", "staggers", "knocked back", "sent flying" };
    static readonly string[] HabitNamesEn = { "idle", "relentless lights", "heavy or charge", "rapid steps", "shield turtle", "feint", "kiting" };
    static readonly string[] ResponseNamesEn = { "none", "guard", "sidestep", "backstep", "parry", "counter" };
    static readonly string[] ArcNamesEn = { "from the left", "from the right", "overhead", "straight on" };
    static readonly string[] IncomingNamesEn = { "from your right", "from your left", "overhead", "straight ahead" };
    static readonly string[] DamageElementNamesEn = { "mana", "fire", "frost", "lightning", "nature", "light", "dark" };
    static readonly string[] StageNamesEn = { "empty plot", "foundation", "framing", "cottage", "house", "manor" };
    static readonly string[] TradeNamesEn = { "Apothecary", "Tannery", "Smithy", "Cookhouse", "Tailory" };
    static readonly string[] DistrictNamesEn = { "noble quarter", "middle ward", "outer ring" };

    static readonly string[] NpcStateNamesEn =
    {
        "resting in the hall", "heading to the desk", "waiting for a party", "heading out on quest",
        "out on quest", "returning", "walking home", "at home", "following the GuildMaster", "chatting",
        "strolling through town", "applying for a plot", "in the square", "checking the board",
    };

    static readonly string[] CombatPassiveNamesEn =
    {
        "Anvil Arm", "Feral Chain", "Battle Rhythm", "Tanned Hide", "Second Wind", "Momentum", "Steadfast", "Guardbreaker",
        "Bulwark Arm", "Deep Shield", "Immovable", "Iron Habit", "Commanding Voice", "Blade Behind Shield", "Living Bulwark", "Heavy Blow",
        "Deep Breath", "Latent Ki", "Forearms", "Stone Knuckles", "Charged Fist", "Brawler's Pace", "Slipstep", "Counterstep",
        "Silent Steps", "Opening", "Cold Pulse", "Vital Point", "Quick Reflex", "Loose Hand", "Vanish", "Weightless",
        "True Range", "Quick Draw", "Light Quiver", "Sure Step", "Keen Foot", "Swift Flight", "Short Volley", "Long Leap",
        "Focus", "Nimble Tongue", "Arcane Economy", "Long Reach", "Cool Mind", "Overcharge", "Split Bolt", "Open Channel",
        "Lingering Shadow", "Cold Ash", "Bloodthirst", "Flesh as Coin", "Crimson Debt", "Deep Curse", "Long Dusk", "Contagion",
        "Warm Hands", "Brief Prayer", "Triage", "Long Blessing", "Clean Hands", "Steady Hands", "Serene Spring", "Stern Light",
        "Second Step", "Breather", "Opportunist", "Cold Blood", "Back to Back", "Pack Mule", "Adrenaline", "First Strike",
    };

    static string EnemyNameEn(EnemySpec e)
    {
        if (e.Bandit) return "Bandit";
        bool dire = e.Species == Species.Wolf && e.Elite != EliteKind.None;
        var parts = new List<string>();
        if (e.Small) parts.Add("Young");
        if (e.Elite != EliteKind.None) parts.Add(e.Elite == EliteKind.Armoured ? "Armoured" : "Swift");
        if (e.Elite == EliteKind.None && e.Trait != EnemyTrait.None) parts.Add(CapitalEn(TraitAdjectivesEn[(int)e.Trait]));
        if (e.Trait2 != EnemyTrait.None) parts.Add(CapitalEn(TraitAdjectivesEn[(int)e.Trait2]));
        if (e.Element != Element.None) parts.Add(ElementNamesEn[(int)e.Element]);
        if (e.Species == Species.Goblin && e.Weapon == GoblinWeapon.Focus) parts.Add("Goblin Shaman");
        else if (dire) parts.Add("Dire Wolf");
        else parts.Add(SpeciesNamesEn[(int)e.Species]);
        if (e.Elite != EliteKind.None && !dire) parts.Add("Elite");
        return string.Join(" ", parts);
    }

    static string WeaponNameEn(Weapon w)
    {
        if (w.Bare) return "Bare Fists";
        string noun = TypeNamesEn[(int)w.Type];
        string mat = MaterialNamesEn[w.Material];
        string name = $"{mat} {noun}";
        if (!Weapon.HasHiddenMagic(w) && w.NameEffect is int effect)
            name = $"{EffectPrefixesEn[effect]} {name}";
        return w.ProperName != null ? $"\"{w.ProperName}\", {name}" : name;
    }

    static string TraitsEn(Weapon w)
    {
        var t = w.Traits;
        string text = $"{FamilyNamesEn[(int)w.Family]} · {HandsNamesEn[(int)t.Hands]} · {DamageKindNamesEn[(int)t.Damage]} · reach {t.Reach:0.#} m · speed {t.Speed:0.##} · {StatNamesEn[(int)t.Stat]}";
        if (t.Power == 0) text += " · non-melee";
        else
        {
            float hit = w.Damage * t.DamageFactor;
            text += $" · hit {hit:0.#} · DPS {hit * t.Speed:0.#}";
            if (t.Power != 1) text += $" · power ×{t.Power:0.##}";
        }
        if (t.Magazine > 0) text += $" · mag {t.Magazine}, reload {t.Reload:0.#} s";
        if (t.Area > 0) text += $" · radius {t.Area:0.#} m";
        if (t.FocusBoost > 0) text += $" · spells +{t.FocusBoost:P0} power";
        if (t.Recovery > 0) text += $" · recovery +{t.Recovery:P0}";
        return text;
    }

    static string StanceEn(string id) => id switch
    {
        "Timida" => "Shy",
        "Rodilla" => "One knee up",
        "Elegante" => "Poised",
        "Cruzar" => "Arms crossed",
        "Cadera" => "Hand on hip",
        "Seiza" => "Seiza",
        "Suelo" => "Cross-legged",
        _ => id,
    };

    static string FaceMoodEn(string id) => id switch
    {
        "neutral" => "Neutral",
        "happy" => "Cheerful",
        "serious" => "Serious",
        "stern" => "Stern",
        "shy" => "Shy",
        "sad" => "Downcast",
        "poker" => "Poker-faced",
        "bored" => "Bored",
        "smug" => "Smug",
        _ => id,
    };

    static string FaceGestureEn(string id) => id switch
    {
        "laugh" => "Laugh",
        "smile" => "Smile",
        "sorrow" => "Sorrow",
        "surprise" => "Surprise",
        "anger" => "Anger",
        "wink" => "Wink",
        "pout" => "Pout",
        _ => id,
    };

    static string DescribeEn(PassiveId p, int rank)
    {
        var d = PassiveCatalog.Of(p);
        int i = Math.Max(rank, 1) - 1;
        float raw = d.Values[i];
        string f = SpecOfEn(p, raw);
        return p switch
        {
            PassiveId.AnvilArm => $"{f} heavy attack and heavy skill damage",
            PassiveId.FeralChain => $"{f} next heavy attack per consecutive heavy without dodging (max {PassiveTuning.FeralChainMaxStacks})",
            PassiveId.BattleRhythm => $"each basic hit trims {f} off cooldowns",
            PassiveId.TannedHide => $"{f} damage taken while attacking",
            PassiveId.SecondWind => $"below {f} HP: heals {SecondWindHealSpec.FormatValue(d.Values2[i])} HP and +{PassiveTuning.SecondWindVigor:0} stamina ({PassiveTuning.SecondWindCooldown:0} s CD)",
            PassiveId.Momentum => $"{f} move speed when chasing a foe's back within {PassiveTuning.MomentumRange:0} m",
            PassiveId.Steadfast => $"uncharged hits don't interrupt your heavy wind-up, dealing {f} damage",
            PassiveId.GuardBreaker => $"{f} stamina cost for foes blocking your heavies",
            PassiveId.BulwarkArm => $"{f} stamina cost on blocked hits",
            PassiveId.DeepShield => $"blocks absorb {f} more damage (cap {CombatTuning.MaxBlockReduction * 100:0}%)",
            PassiveId.Immovable => $"{f} knockback and stagger poise",
            PassiveId.IronHabit => $"in heavy gear: {IronHabitMoveSpec.FormatValue(raw * PassiveTuning.IronHabitMoveShare)} move speed & dodge reach, {f} dodge weight penalty",
            PassiveId.CommandVoice => $"taunts and Guard last {f}",
            PassiveId.ShieldEdge => $"after blocking, your next strike within {PassiveTuning.ShieldEdgeWindow:0} s deals {f} damage",
            PassiveId.LivingBulwark => $"with shield or heavy armour: {f} max health",
            PassiveId.DryBlow => $"your stuns last {f}",
            PassiveId.DeepBreath => $"{f} ki gained from all sources",
            PassiveId.LatentKi => $"start every fight with {f} instead of 0",
            PassiveId.Forearms => $"parry grants {f}",
            PassiveId.StoneKnuckles => $"{f} basic attack damage",
            PassiveId.ChargedFist => $"{f} skill damage while at {PassiveTuning.ChargedFistKiThreshold:0}+ ki",
            PassiveId.BrawlerMomentum => $"attack speed buffs last {f}",
            PassiveId.Slip => $"dodge i-frames last {f}",
            PassiveId.Counterstep => $"last-second dodges within {PassiveTuning.CounterstepWindow:0.0} s grant {f}",
            PassiveId.SilentSteps => $"stealth lasts {f}",
            PassiveId.Advantage => $"{f} backstab damage",
            PassiveId.ColdPulse => $"{f} critical damage",
            PassiveId.VitalPoint => $"{f} crit chance vs enemies not targeting you (cap {StatTuning.CritCap * 100:0}%)",
            PassiveId.Reflexes => $"after dodging, gain Haste for {f}",
            PassiveId.LooseHand => $"{f} cooldown on movement and thrown skills",
            PassiveId.Vanish => $"kills grant stealth for {f} ({PassiveTuning.VanishCooldown:0} s CD)",
            PassiveId.Weightless => $"unarmoured or in light gear, dodges travel {f}",
            PassiveId.RightDistance => $"{f} arrow & bolt damage beyond {PassiveTuning.RightDistanceFrom:0} m",
            PassiveId.QuickHand => $"overdraw charges {f} faster",
            PassiveId.LightQuiver => $"{f} bow & crossbow attack speed",
            PassiveId.SureStep => $"{f} move speed while drawing",
            PassiveId.AlertFoot => $"after a dash, your next shot within {PassiveTuning.AlertFootWindow:0} s deals {f} damage",
            PassiveId.SwiftFlight => $"{f} projectile velocity",
            PassiveId.ShortVolley => $"{f} cooldown on multi-shot skills",
            PassiveId.LongLeap => $"{f} dash and mobility skill distance",
            PassiveId.Concentration => $"{f} damage after {PassiveTuning.ConcentrationDelay:0} s untouched",
            PassiveId.AgileTongue => $"{f} skill cast time and {AgileTongueChargeSpec.FormatValue(raw)} spell charge speed",
            PassiveId.ArcaneEconomy => $"a skill landing {PassiveTuning.ArcaneEconomyMinHits}+ hits refunds {f} (once per cast)",
            PassiveId.LongWave => $"{f} skill max range (radius unchanged)",
            PassiveId.ColdMind => $"{f} chance to resist cast interruption",
            PassiveId.Overcharge => $"{f} chance to overcharge skills (+{(PassiveTuning.OverchargeDamage - 1) * 100:0}% damage)",
            PassiveId.ExtraProjectile => $"{f} chance to fire an extra projectile",
            PassiveId.OpenChannel => $"move at {f} speed while channelling mana",
            PassiveId.LingeringShadow => $"ground zone skills last {f} longer",
            PassiveId.ColdAsh => $"{f} damage against Cursed or Poisoned targets",
            PassiveId.Thirst => $"{f} stronger life-drain healing",
            PassiveId.FleshAsCoin => $"blood-cost skills deal {f} damage",
            PassiveId.CrimsonDebt => $"{f} skill health cost",
            PassiveId.DeepCurse => $"Curse cuts enemy damage & healing by an extra {f}",
            PassiveId.LongDusk => $"Curse lasts {f}",
            PassiveId.Contagion => $"when a cursed foe dies, Curse jumps to the nearest target within {f}",
            PassiveId.WarmHands => $"{f} healing output",
            PassiveId.BriefWord => $"{f} cast time on healing skills",
            PassiveId.Triage => $"healing allies under {PassiveTuning.TriageThreshold * 100:0}% HP restores {f} more",
            PassiveId.LongBlessing => $"Blessing lasts {f}",
            PassiveId.CleanHands => $"{f} cooldown on cleanse skills",
            PassiveId.SteadyHands => $"{f} cast-time movement slow",
            PassiveId.SereneSpring => $"{f} mana cost on healing skills",
            PassiveId.SternLight => $"{f} Light damage",
            PassiveId.SecondStep => $"{f} dodge stamina cost",
            PassiveId.Breather => $"{f} stamina regen after {PassiveTuning.BreatherDelay:0} s out of combat actions",
            PassiveId.Opportunist => $"{f} damage against stunned or downed foes",
            PassiveId.ColdBlood => $"{f} negative status duration taken",
            PassiveId.BackToBack => $"{f} damage taken with an ally within {PassiveTuning.BackToBackRange:0} m",
            PassiveId.PackMule => $"{f} encumbrance sprint penalty",
            PassiveId.Adrenaline => $"up to {f} speed as health drops",
            PassiveId.FirstStrike => $"{f} damage on your opening hit per enemy",
            _ => "",
        };
    }

    static string SpecOfEn(PassiveId p, float raw)
    {
        if (p == PassiveId.LatentKi) return $"{raw:0} ki";
        if (p == PassiveId.Forearms || p == PassiveId.Counterstep) return $"+{raw:0} ki";
        if (p == PassiveId.ArcaneEconomy) return $"+{raw:0} mana";
        return SpecOf(p).FormatValue(raw);
    }

    static string SkillFactsEn(SkillRecipe r)
    {
        string element = r.Element != Element.None ? DamageOf(r.Element) : !r.Has(SkillEffectKind.Damage) ? null : r.Pure ? DamageOf(Element.None) : "weapon element";
        string res = r.Resource == SkillResource.Mana ? "mana" : r.Resource == SkillResource.Ki ? "ki" : "stamina";
        string cost = r.Cost > 0 ? $"{r.Cost:0} {res}" : "free";
        if (r.LifeShare > 0) cost += $" + {r.LifeShare * 100:0}% HP";
        return (element != null ? $"Element: {element} · " : "Non-damaging · ") + $"Cost: {cost} · CD: {r.Cooldown:0.#} s";
    }

    static string PassiveTooltipEn(PassiveId id, int rank, int pointsLeft)
    {
        var sb = new StringBuilder();
        sb.Append(Of(id)).Append(" · Rank ").Append(rank).Append('/').Append(PassiveTuning.Ranks);
        sb.Append('\n');
        if (rank <= 0) sb.Append("Unlearned · ");
        sb.Append(DescribeEn(id, rank));

        sb.Append('\n');
        for (int r = 1; r <= PassiveTuning.Ranks; r++)
        {
            int cost = PassiveTuning.RankCost[r - 1];
            string costText = cost == 1 ? "1 pt" : $"{cost} pts";
            string line = $"Rank {r}: {PassiveFigure(id, r)} ({costText})";
            sb.Append('\n');
            if (r == rank)
                sb.Append("<color=#FFD76A>▸ ").Append(line).Append("</color>");
            else
                sb.Append("  ").Append(line);
        }

        sb.Append('\n');
        if (rank >= PassiveTuning.Ranks)
            sb.Append("Maxed");
        else
        {
            int cost = PassiveTuning.RankCost[rank];
            string gain = PassiveGainFigure(id, rank);
            string costWord = cost == 1 ? "1 pt" : $"{cost} pts";
            if (cost > 1)
                sb.Append("Next: ").Append(gain).Append(" (").Append(PassiveGainFigure(id, rank, cost)).Append(" per pt · ").Append(costWord).Append(')');
            else
                sb.Append("Next: ").Append(gain).Append(" (").Append(costWord).Append(')');
            sb.Append("\nPoints available: ").Append(pointsLeft);
        }
        return sb.ToString();
    }

    static string SkillTooltipEn(SkillRecipe r, BossGear gear, StatBlock stats, PassiveCombat passives)
    {
        if (r == null) return string.Empty;
        stats ??= StatBlock.Reference();
        var loadout = SkillRules.EffectiveLoadout(gear);
        float ammo = SkillRules.AmmoDamageFactor(loadout, gear);
        var basic = CombatRules.Light(loadout, 0);
        var element = r.Pure ? Element.None : r.Element != Element.None ? r.Element : basic.Element;
        float rangeFactor = passives?.SkillRangeFactor ?? 1f;

        var lines = new List<string> { Skill(r) };
        string blurb = SkillBlurbEn(r);
        if (!string.IsNullOrWhiteSpace(blurb)) lines.Add(blurb);

        if (r.Has(SkillEffectKind.Damage))
        {
            float dmgPct = r.Sum(SkillEffectKind.Damage);
            float hit = SkillRules.ExpectedHit(loadout, r, stats, passives, ammo);
            int extraPulses = SkillRules.ZoneExtraHits(r, passives?.ZoneDurationFactor(r) ?? 1f);
            int totalHits = Math.Max(1, r.Hits + extraPulses) * Math.Max(1, r.Arrows);
            string elemNote = element != Element.None ? $" ({DamageOf(element)})" : r.Pure ? " (pure)" : "";
            string dmgLine = totalHits > 1
                ? $"Damage: {dmgPct:0.#}% base per hit · {hit:0.#} × {totalHits} = {hit * totalHits:0.#}{elemNote}"
                : $"Damage: {dmgPct:0.#}% base · {hit:0.#}{elemNote}";
            if (r.Has(SkillEffectKind.BackBonus))
                dmgLine += $" · +{r.Sum(SkillEffectKind.BackBonus):0.#}% from behind";
            lines.Add(dmgLine);
            if (r.Has(SkillEffectKind.Drain))
                lines.Add($"Life steal: {r.Sum(SkillEffectKind.Drain) * (passives?.DrainHealFactor ?? 1f):0.#}% of damage");
        }

        if (r.Has(SkillEffectKind.Heal))
        {
            float healPct = r.Sum(SkillEffectKind.Heal);
            float heal = SkillRules.ExpectedHeal(loadout, r, stats, passives, ammo);
            int extraPulses = SkillRules.ZoneExtraHits(r, passives?.ZoneDurationFactor(r) ?? 1f);
            int totalHeals = Math.Max(1, r.Hits + extraPulses);
            lines.Add(totalHeals > 1
                ? $"Healing: {healPct:0.#}% per pulse · {heal:0.#} × {totalHeals} = {heal * totalHeals:0.#} HP"
                : $"Healing: {healPct:0.#}% · {heal:0.#} HP");
        }

        if (SkillRules.Shields(r))
        {
            float maxMana = StatRules.MaxMana(stats);
            float healPower = SkillRules.AlwaysOnHeal(SkillRules.BasePower(loadout, ammo), stats, passives);
            float pts = SkillRules.BarrierPoints(r, maxMana, healPower);
            string pct = r.Has(SkillEffectKind.ManaBarrier)
                ? $"{r.Sum(SkillEffectKind.ManaBarrier):0.#}% max mana"
                : $"{r.Sum(SkillEffectKind.Barrier):0.#}% healing power";
            lines.Add($"Barrier: {pct} · {pts:0.#} pts ({r.Duration:0.#} s)");
        }

        if (r.Has(SkillEffectKind.Stun))
            lines.Add($"Stun: {r.Sum(SkillEffectKind.Stun) + (passives?.StunBonus ?? 0f):0.##} s");
        if (r.Has(SkillEffectKind.Slow))
            lines.Add($"Slow: {r.Sum(SkillEffectKind.Slow):0.##} s");

        foreach (var e in r.Effects)
        {
            if (e.Kind == SkillEffectKind.Inflict)
                lines.Add($"Status: {Of(e.Status)} ({StatusSeconds(e.Status, passives):0.##} s)");
            else if (e.Kind == SkillEffectKind.InflictElement)
            {
                if (SkillRules.StatusOf(element) is Status es)
                    lines.Add($"Status: {Of(es)} ({StatusSeconds(es, passives):0.##} s)");
                else
                    lines.Add("Status: matches weapon element");
            }
            else if (e.Kind == SkillEffectKind.Grant)
                lines.Add($"Grants: {Of(e.Buff)} ({EffectiveBuffSeconds(e, passives):0.#} s)");
        }

        if (r.Has(SkillEffectKind.Stealth))
            lines.Add($"Stealth: {r.Sum(SkillEffectKind.Stealth) + (passives?.StealthBonus ?? 0f):0.#} s");
        if (r.Has(SkillEffectKind.Provoke))
        {
            float baseProv = r.Sum(SkillEffectKind.Provoke) > 0f ? r.Sum(SkillEffectKind.Provoke) : SkillTuning.ProvokeSeconds;
            lines.Add($"Taunt: {baseProv + (passives?.CommandSeconds ?? 0f):0.#} s");
        }
        if (r.Has(SkillEffectKind.Silence)) lines.Add("Interrupts and silences");
        if (r.Has(SkillEffectKind.Cleanse)) lines.Add("Cleanses one negative status");
        if (r.Has(SkillEffectKind.GainKi)) lines.Add($"Generates: +{r.Sum(SkillEffectKind.GainKi):0} ki");
        if (r.Has(SkillEffectKind.Riposte)) lines.Add($"Riposte window: {r.Sum(SkillEffectKind.Riposte):0.##} s");
        if (r.Has(SkillEffectKind.Push)) lines.Add($"Knockback force: {r.Sum(SkillEffectKind.Push):0.#}");
        if (r.Has(SkillEffectKind.ForcedPush)) lines.Add($"Push distance: {r.Sum(SkillEffectKind.ForcedPush):0.#} m");
        if (r.Has(SkillEffectKind.SelfDash))
        {
            float rawDash = r.Sum(SkillEffectKind.SelfDash);
            float effDash = Math.Abs(rawDash) + (passives?.DodgeReachBonus ?? 0f);
            lines.Add($"Dash: {effDash:0.#} m {(rawDash < 0f ? "backward" : "forward")}");
        }

        if (r.Range > 0f) lines.Add($"Range: {r.Range * rangeFactor:0.#} m");
        if (SkillRules.IsZone(r)) lines.Add($"Zone duration: {SkillRules.ZoneDuration(r, passives?.ZoneDurationFactor(r) ?? 1f):0.#} s");

        string resName = r.Resource == SkillResource.Mana ? "mana" : r.Resource == SkillResource.Ki ? "ki" : "stamina";
        if (r.Cost > 0f)
        {
            float costFactor = CombatRules.SkillCostFactor(loadout, r, passives?.SkillCostFactor(r) ?? 1f);
            lines.Add($"Cost: {r.Cost * costFactor:0.#} {resName}");
        }
        else if (r.LifeShare <= 0f)
            lines.Add("Cost: free");

        if (r.LifeShare > 0f)
        {
            float effShare = r.LifeShare * (passives?.SkillLifeCostFactor(r) ?? 1f);
            bool shieldOrHeavy = loadout.HasShield || loadout.WeightClass == WeightClass.Heavy;
            float maxHp = StatRules.MaxHealth(stats) * (passives?.MaxHealthFactor(shieldOrHeavy) ?? 1f);
            lines.Add($"Health cost: {effShare * 100f:0.#}% ({maxHp * effShare:0.#} HP)");
        }
        if (r.Cooldown > 0f)
        {
            float effCd = Math.Max(0f, r.Cooldown * (passives?.SkillCooldownFactor(r) ?? 1f) - (passives?.SkillCooldownReduction(r) ?? 0f));
            lines.Add($"Cooldown: {effCd:0.##} s");
        }
        if (r.Prep > 0f)
        {
            float passivePrep = passives?.SkillPrepFactorFor(r) ?? 1f;
            lines.Add($"Cast time: {r.Prep * CombatRules.SkillPrepFactor(loadout, r, passivePrep):0.##} s");
        }
        if (r.Has(SkillEffectKind.Damage) || r.Has(SkillEffectKind.Heal))
            lines.Add("Before resistances and criticals");
        return string.Join("\n", lines);
    }

    public static string WaveName(int index, string spanishFallback)
    {
        if (!Loc.IsEnglish) return spanishFallback;
        return index switch
        {
            0 => "Single slime",
            1 => "Three slimes",
            2 => "Goblin gang",
            3 => "Wolf pack",
            4 => "Mixed wave",
            5 => "Boss: Hobgoblin Chieftain",
            6 => "Shaman apprentice",
            _ => spanishFallback,
        };
    }

    static string CapitalEn(string s) => string.IsNullOrEmpty(s) ? "" : char.ToUpperInvariant(s[0]) + s.Substring(1);
}
