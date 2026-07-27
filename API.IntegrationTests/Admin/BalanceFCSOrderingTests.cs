namespace BackBase.API.IntegrationTests.Admin;

using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using BackBase.API.DTOs;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Domain.Enums;
using Xunit.Abstractions;

/// <summary>
/// Regression guard for the F -> C -> S enemy difficulty curve produced by the rank-scaled
/// EnemyLoadoutFactory (AB#805 / AB#802). Captures the Warrior-vs-EnemyWarrior matchup at three rank
/// anchors across levels 10/30/50 with a fixed seed, logs the raw numbers, and asserts the
/// expected monotonic ordering on winner-HP%. Precise tuning of the fractions remains an
/// AB#802 follow-up -- this test only protects the SHAPE of the curve, not absolute values.
/// </summary>
[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class BalanceFCSOrderingTests : IntegrationTestBase
{
    private const int Seed = 42;
    private const int Samples = 50;
    private static readonly int[] Levels = { 10, 30, 50 };

    private readonly ITestOutputHelper _output;

    public BalanceFCSOrderingTests(CustomWebApplicationFactory factory, ITestOutputHelper output) : base(factory)
    {
        _output = output;
    }

    [Fact]
    public async Task Balance_F_C_S_Ordering_HoldsAcrossLevels()
    {
        // Arrange
        var adminClient = await CreateAdminClientAsync();

        // Act -- pull a report per rank.
        var fReport = await FetchReportAsync(adminClient, rank: "F");
        var cReport = await FetchReportAsync(adminClient, rank: "C");
        var sReport = await FetchReportAsync(adminClient, rank: "S");

        // Log raw per-level numbers so the user can read the actual F -> S curve.
        LogReport("F", QuestRank.F, fReport);
        LogReport("C", QuestRank.C, cReport);
        LogReport("S", QuestRank.S, sReport);

        // Assert -- the SHAPE of the curve must hold per level: easier enemies (F) leave the
        // player with more HP than C, and C leaves more HP than S. Precise win-rate targets are
        // an AB#802 follow-up; here we only protect monotonicity.
        foreach (var level in Levels)
        {
            var f = FindWarriorVsEnemy(fReport, QuestRank.F, level);
            var c = FindWarriorVsEnemy(cReport, QuestRank.C, level);
            var s = FindWarriorVsEnemy(sReport, QuestRank.S, level);

            Assert.True(
                f.AvgWinnerHpRemainingPct >= c.AvgWinnerHpRemainingPct,
                $"level={level}: F winnerHp%={f.AvgWinnerHpRemainingPct:F1} must be >= C winnerHp%={c.AvgWinnerHpRemainingPct:F1}");
            Assert.True(
                c.AvgWinnerHpRemainingPct >= s.AvgWinnerHpRemainingPct,
                $"level={level}: C winnerHp%={c.AvgWinnerHpRemainingPct:F1} must be >= S winnerHp%={s.AvgWinnerHpRemainingPct:F1}");
        }
    }

    private async Task<CombatBalanceReportResponseDto> FetchReportAsync(HttpClient adminClient, string rank)
    {
        var url = TestConstants.Urls.CombatBalanceUrlWith(Levels, samples: Samples, seed: Seed, rank: rank);
        var response = await adminClient.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var report = await response.Content.ReadFromJsonAsync<CombatBalanceReportResponseDto>(JsonOptions);
        Assert.NotNull(report);
        return report!;
    }

    private void LogReport(string rankLabel, QuestRank rank, CombatBalanceReportResponseDto report)
    {
        _output.WriteLine($"--- Rank {rankLabel} (seed={Seed}, samples={Samples}) ---");
        foreach (var level in Levels)
        {
            var m = FindWarriorVsEnemy(report, rank, level);
            // WinRateA is already on the 0..100 percent scale (GameMath.PercentScale).
            _output.WriteLine(string.Format(
                CultureInfo.InvariantCulture,
                "level={0}, winRate={1:F1}%, avgRounds={2:F2}, winnerHp%={3:F1}",
                level, m.WinRateA, m.AvgRounds, m.AvgWinnerHpRemainingPct));
        }
    }

    private static MatchupReportResponseDto FindWarriorVsEnemy(
        CombatBalanceReportResponseDto report, QuestRank rank, int level)
    {
        var rankBracket = report.RankBrackets.Single(rb => rb.Rank == rank);
        var bracket = rankBracket.Brackets.Single(b => b.Level == level);
        return bracket.Matchups.Single(m => m.SideA == "Warrior" && m.SideB == "EnemyWarrior");
    }
}
