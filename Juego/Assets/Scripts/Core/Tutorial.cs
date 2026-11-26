using System;

namespace AdventurersGuild.Core
{
    // Ordered steps of the Boss onboarding tutorial led by the kingdom's advisor.
    // Saved by enum value (SaveData.TutorialStep); only append new values at the end if ever extended.
    public enum TutorialStep
    {
        Welcome = 0,       // 1) Advisor welcomes the reincarnated Boss and explains where they are and why summoned
        ClassCrystal = 1,  // 2) Walk to the vocation crystal and verify class
        BossDesk = 2,      // 3) Advisor explains the guild and Boss desk; wait until Boss opens the desk menu
        BuildMode = 3,     // 4) Advisor teaches build mode (B); wait until opened and closed
        StartingGold = 4,  // 5) Advisor hands over Guild.StartingCopper (5 silver)
        NpcTutorial = 5,   // 6) NPCs begin arriving; short explanation of missions and the counter
        Done = 6,          // Tutorial finished or skipped (also the default for Adventurer mode, fixtures, and saves < v52)
    }

    // Events that drive BossTutorial progression; each step advances only on its matching event.
    public enum TutorialEvent
    {
        WelcomeCompleted,
        ClassVerified,
        BossDeskOpened,
        BuildModeOpened,
        BuildModeClosed,
        GoldHandedOver,
        NpcTutorialCompleted,
    }

    // Pure Boss tutorial progression rules (no Unity types).
    // Default state is Done with GoldGranted = true so test guilds, Adventurer mode and pre-v52 saves skip it.
    public sealed class BossTutorial
    {
        public TutorialStep Step { get; private set; } = TutorialStep.Done;
        public bool GoldGranted { get; private set; } = true;
        public bool BuildModeOpened { get; private set; }

        public bool IsActive => Step != TutorialStep.Done;
        public bool AllowsArrivals => Step >= TutorialStep.NpcTutorial;
        public bool RequiresPlayerAction => Step == TutorialStep.ClassCrystal
            || Step == TutorialStep.BossDesk
            || Step == TutorialStep.BuildMode;

        // Starts a fresh Boss tutorial at Step 1; caller sets guild copper to 0 until Step 5 grants StartingCopper.
        public void Start()
        {
            Step = TutorialStep.Welcome;
            GoldGranted = false;
            BuildModeOpened = false;
        }

        // Restores validated tutorial state from a save file.
        public void Restore(TutorialStep step, bool goldGranted, bool buildModeOpened)
        {
            Step = Enum.IsDefined(typeof(TutorialStep), step) ? step : TutorialStep.Done;
            GoldGranted = goldGranted;
            BuildModeOpened = Step == TutorialStep.BuildMode && buildModeOpened;
        }

        // Advances the tutorial only when ev matches the current step. Returns true if state changed.
        public bool Advance(TutorialEvent ev, ref int copper)
        {
            switch (Step)
            {
                case TutorialStep.Welcome:
                    if (ev != TutorialEvent.WelcomeCompleted) return false;
                    Step = TutorialStep.ClassCrystal;
                    return true;

                case TutorialStep.ClassCrystal:
                    if (ev != TutorialEvent.ClassVerified) return false;
                    Step = TutorialStep.BossDesk;
                    return true;

                case TutorialStep.BossDesk:
                    if (ev != TutorialEvent.BossDeskOpened) return false;
                    Step = TutorialStep.BuildMode;
                    BuildModeOpened = false;
                    return true;

                case TutorialStep.BuildMode:
                    if (ev == TutorialEvent.BuildModeOpened)
                    {
                        if (BuildModeOpened) return false;
                        BuildModeOpened = true;
                        return true;
                    }
                    if (ev == TutorialEvent.BuildModeClosed && BuildModeOpened)
                    {
                        BuildModeOpened = false;
                        Step = TutorialStep.StartingGold;
                        return true;
                    }
                    return false;

                case TutorialStep.StartingGold:
                    if (ev != TutorialEvent.GoldHandedOver) return false;
                    GrantStartingGoldIfNeeded(ref copper);
                    Step = TutorialStep.NpcTutorial;
                    return true;

                case TutorialStep.NpcTutorial:
                    if (ev != TutorialEvent.NpcTutorialCompleted) return false;
                    Step = TutorialStep.Done;
                    return true;

                default:
                    return false;
            }
        }

        // Finishes the tutorial immediately, granting Guild.StartingCopper once if not yet granted.
        // Returns true if the tutorial was active or gold was granted.
        public bool Skip(ref int copper)
        {
            bool changed = IsActive || !GoldGranted;
            if (!changed) return false;
            GrantStartingGoldIfNeeded(ref copper);
            Step = TutorialStep.Done;
            BuildModeOpened = false;
            return true;
        }

        void GrantStartingGoldIfNeeded(ref int copper)
        {
            if (GoldGranted) return;
            copper += Guild.StartingCopper;
            GoldGranted = true;
        }
    }
}
