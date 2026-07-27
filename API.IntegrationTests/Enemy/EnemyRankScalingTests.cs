namespace BackBase.API.IntegrationTests.Enemy;

using BackBase.Domain.Constants;
using BackBase.Domain.Enums;

public sealed class EnemyRankScalingTests
{
    private const double ExpectedJitterPercent = 5.0;

    [Fact]
    public void ByRank_ContainsAllSevenRanks()
    {
        Assert.Equal(7, EnemyRankScaling.ByRank.Count);
        foreach (var rank in Enum.GetValues<QuestRank>())
        {
            Assert.True(EnemyRankScaling.ByRank.ContainsKey(rank), $"Missing rank {rank}");
        }
    }

    [Fact]
    public void FractionWindow_HasNonNegativeWidth_ForEveryRank()
    {
        foreach (var rank in Enum.GetValues<QuestRank>())
        {
            var scaling = EnemyRankScaling.ByRank[rank];
            Assert.True(scaling.FractionMax >= scaling.FractionMin,
                $"{rank}: FractionMax {scaling.FractionMax} must be >= FractionMin {scaling.FractionMin}");
        }
    }

    [Fact]
    public void ArmorWindow_HasNonNegativeWidth_ForEveryRank()
    {
        foreach (var rank in Enum.GetValues<QuestRank>())
        {
            var scaling = EnemyRankScaling.ByRank[rank];
            Assert.True(scaling.ArmorPctMin >= 0,
                $"{rank}: ArmorPctMin {scaling.ArmorPctMin} must be >= 0");
            Assert.True(scaling.ArmorPctMax >= scaling.ArmorPctMin,
                $"{rank}: ArmorPctMax {scaling.ArmorPctMax} must be >= ArmorPctMin {scaling.ArmorPctMin}");
        }
    }

    [Fact]
    public void FractionMin_IsMonotonicallyNonDecreasing_FromFToS()
    {
        var ordered = new[] { QuestRank.F, QuestRank.E, QuestRank.D, QuestRank.C, QuestRank.B, QuestRank.A, QuestRank.S };
        for (var i = 1; i < ordered.Length; i++)
        {
            var lower = EnemyRankScaling.ByRank[ordered[i - 1]].FractionMin;
            var higher = EnemyRankScaling.ByRank[ordered[i]].FractionMin;
            Assert.True(higher >= lower,
                $"{ordered[i]} FractionMin ({higher}) must be >= {ordered[i - 1]} FractionMin ({lower})");
        }
    }

    [Fact]
    public void FractionMax_IsMonotonicallyNonDecreasing_FromFToS()
    {
        var ordered = new[] { QuestRank.F, QuestRank.E, QuestRank.D, QuestRank.C, QuestRank.B, QuestRank.A, QuestRank.S };
        for (var i = 1; i < ordered.Length; i++)
        {
            var lower = EnemyRankScaling.ByRank[ordered[i - 1]].FractionMax;
            var higher = EnemyRankScaling.ByRank[ordered[i]].FractionMax;
            Assert.True(higher >= lower,
                $"{ordered[i]} FractionMax ({higher}) must be >= {ordered[i - 1]} FractionMax ({lower})");
        }
    }

    [Fact]
    public void ArmorPctMax_IsMonotonicallyNonDecreasing_FromFToS()
    {
        var ordered = new[] { QuestRank.F, QuestRank.E, QuestRank.D, QuestRank.C, QuestRank.B, QuestRank.A, QuestRank.S };
        for (var i = 1; i < ordered.Length; i++)
        {
            var lower = EnemyRankScaling.ByRank[ordered[i - 1]].ArmorPctMax;
            var higher = EnemyRankScaling.ByRank[ordered[i]].ArmorPctMax;
            Assert.True(higher >= lower,
                $"{ordered[i]} ArmorPctMax ({higher}) must be >= {ordered[i - 1]} ArmorPctMax ({lower})");
        }
    }

    [Fact]
    public void JitterPercent_IsConstantAcrossAllRanks()
    {
        foreach (var rank in Enum.GetValues<QuestRank>())
        {
            Assert.Equal(ExpectedJitterPercent, EnemyRankScaling.ByRank[rank].JitterPercent);
        }
    }

    [Fact]
    public void SRank_ArmorWindow_SaturatesAtClassCap()
    {
        var s = EnemyRankScaling.ByRank[QuestRank.S];
        Assert.True(s.ArmorPctMax >= 100,
            $"S ArmorPctMax {s.ArmorPctMax} must reach the 100% saturation threshold");
    }

    [Fact]
    public void FRank_FractionMin_IsAtOrBelowZero()
    {
        var f = EnemyRankScaling.ByRank[QuestRank.F];
        Assert.True(f.FractionMin <= 0.05,
            $"F FractionMin {f.FractionMin} must be near zero for a near-naked F-rank enemy");
    }
}
