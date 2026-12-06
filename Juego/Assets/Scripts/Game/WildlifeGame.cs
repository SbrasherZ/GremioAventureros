// Balance constants for huntable wildlife behaviour in forest and meadow outings.

public static class WildlifeGameTuning
{
    public const float WildGrazeRadius = 4f;
    public const float WildGrazeSpeedFactor = 0.35f;
    public const float WildGrazePauseMin = 2.0f;
    public const float WildGrazePauseMax = 4.5f;
    public const float WildGrazeMoveTimeout = 5.0f;
    public const float WildGrazeTurnSpeed = 120f;
    public const float WildGrazeArriveRadius = 0.35f;
    public const float WildFleeSeconds = 6f;
    public const float WildSafeDistance = 30f;
    public const float WildFleeTurnSpeed = 500f;
    public const float WildFleeStepAhead = 2.5f;
    public const float WildFleePointDistance = 12f;
    public const float WildRabbitGrassSearchRadius = 8f;
    public const int WildRabbitGrassScoreBonus = 10;
    public const float WildClearLookDistance = 4f;
    public const float WildClearSteerStepDeg = 35f;

    // Hunter wolves (wild wolves that patrol and hunt non-boar prey while calm)
    public const int HunterWolvesPerMap = 1;
    public const float HunterSpawnMinDistance = 8f;
    public const float HunterSpawnMaxDistance = 12f;
    public const float HunterPatrolSpeedFactor = 0.4f;
    public const float HunterPatrolRadius = 25f;
    public const float HunterPatrolMinDistance = 10f;
    public const float HunterPatrolFallbackMinDistance = 4f;
    public const float HunterPatrolArriveRadius = 0.5f;
    public const float HunterPatrolMoveTimeout = 14f;
    public const float HunterPatrolTurnSpeed = 140f;
    public const float HunterPauseMin = 2f;
    public const float HunterPauseMax = 5f;
    public const float HunterSightInterval = 0.5f;
    public const float HunterSightRange = 22f;
    public const float HunterChaseSpeedFactor = 0.95f;
    public const float HunterChaseSeconds = 10f;
    public const float HunterChaseTurnSpeed = 420f;
    public const float HunterLoseRange = 30f;
    public const float HunterKillReach = 0.6f;
    public const float HunterEatRange = 1.5f;
    public const float HunterEatSecondsMin = 12f;
    public const float HunterEatSecondsMax = 20f;
    public const float HunterDenPauseMin = 6f;
    public const float HunterDenPauseMax = 10f;
    public const float HunterEatHeadPitch = 34f;
    public const float HunterEatTorsoPitch = 6f;
    public const float PreyFleeFromWolfRange = 16f;
    public const float PreyWolfScanInterval = 0.3f;
    public const float GameGoalSlack = 1.5f;
}
