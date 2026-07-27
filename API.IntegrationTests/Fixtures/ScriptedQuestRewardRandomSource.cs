namespace BackBase.API.IntegrationTests.Fixtures;

using BackBase.Domain.Constants;
using BackBase.Domain.Interfaces;

// Deterministic IRandomSource that pins the REWARD split produced by QuestGenerator so quest
// completion tests never depend on an unseeded draw.
//
// QuestGenerator computes, at a fixed player level:
//   goldMax = GoldPerPlayerLevel * rewardFactor * rankMultiplier * cost
//   gold    = round(goldMax * (1 - xpShare)),  xp = round(xpMax * xpShare)
// with cost = NextInt(MinCostMultiplier, MaxCostMultiplier) and
//      xpShare = NextInt(XpSharePercentMin, XpSharePercentMax) / PercentScale.
//
// This source returns minInclusive for every range-bounded draw EXCEPT the xpShare draw, which it
// pins to a chosen percent. For a freshly created character (level 1) that fixes:
//   * the weighted rank roll to the bottom of the table -> rank F (rankMultiplier = 1)
//   * cost -> MinCostMultiplier (1)  => goldMax = GoldPerPlayerLevel (4)
//   * xpShare -> the configured percent
// so the reward split is fully deterministic. Collisions with the (20, 80) range elsewhere (e.g.
// enemy armor draws) only ever yield a valid in-range value and never affect these tests, which
// overwrite the quest enemy via SQL anyway.
//
// NextPercent / NextBool / NextDouble are never reached during quest generation; they are
// implemented to the lowest deterministic value for safety.
public sealed class ScriptedQuestRewardRandomSource : IRandomSource
{
    private const int XpShareMin = (int)(QuestRewardConstants.MinXpRewardShare * GameMath.PercentScale);
    private const int XpShareMax = (int)(QuestRewardConstants.MaxXpRewardShare * GameMath.PercentScale);

    // xpShare = 0.50 at rank F / cost 1 / level 1 -> gold = round(4 * 0.50) = 2, xp = round(100 * 0.50) = 50.
    private const int BalancedXpSharePercent = 50;

    private readonly int _xpSharePercent;

    private ScriptedQuestRewardRandomSource(int xpSharePercent) => _xpSharePercent = xpSharePercent;

    // Forces a generated quest whose xp AND gold rewards are both strictly positive, so a victory
    // deterministically exercises the AddExperience and AddGold paths.
    public static ScriptedQuestRewardRandomSource PositiveGold() => new(BalancedXpSharePercent);

    public int NextInt(int minInclusive, int maxInclusive)
        => minInclusive == XpShareMin && maxInclusive == XpShareMax ? _xpSharePercent : minInclusive;

    public int NextPercent() => 0;

    public bool NextBool() => true;

    public double NextDouble(double minInclusive, double maxInclusive) => minInclusive;
}
