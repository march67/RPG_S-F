namespace BackBase.Domain.Constants;

public static class EnemyGenerationConstants
{
    public const double WeaknessFactorAtLowestRank = 0.6;
    public const double WeaknessFactorRankSpan = 0.5;
    public const int HighestRankIndex = 6;

    public const double EnemyLevelScalingStep = 0.20;

    public const int AttributeLevelBudgetBase = 15;

    public const int EnemyBudgetMultiplier = 5;

    public const double PrimaryAttributeBudgetShare = 0.6;

    public const int EnemyWeaponDamageBaseMin = 1;
    public const int EnemyWeaponDamageBaseMax = 2;
    public const double EnemyWeaponDamagePerLevel = 0.16;
}
