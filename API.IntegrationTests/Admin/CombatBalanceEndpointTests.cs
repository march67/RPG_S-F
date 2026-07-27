namespace BackBase.API.IntegrationTests.Admin;

using System.Net;
using System.Net.Http.Json;
using BackBase.API.DTOs;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Application.Constants;
using BackBase.Domain.Constants;
using BackBase.Domain.Enums;

[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class CombatBalanceEndpointTests : IntegrationTestBase
{
    private const int FastSamples = 5;
    private const int AllRanksCount = 7;

    public CombatBalanceEndpointTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task GetCombatBalance_AdminWithValidParams_DefaultsToAllRanks()
    {
        // Arrange
        var adminClient = await CreateAdminClientAsync();
        var url = TestConstants.Urls.CombatBalanceWith(new[] { 10, 50 }, samples: FastSamples);

        // Act
        var response = await adminClient.GetAsync(url);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var report = await response.Content.ReadFromJsonAsync<CombatBalanceReportResponseDto>(JsonOptions);
        Assert.NotNull(report);
        Assert.NotNull(report.RankBrackets);
        Assert.Equal(AllRanksCount, report.RankBrackets.Count);

        foreach (var rankBracket in report.RankBrackets)
        {
            Assert.NotNull(rankBracket.Brackets);
            Assert.Equal(2, rankBracket.Brackets.Count);

            var levels = rankBracket.Brackets.Select(bracket => bracket.Level).ToList();
            Assert.Contains(10, levels);
            Assert.Contains(50, levels);

            foreach (var bracket in rankBracket.Brackets)
            {
                Assert.NotNull(bracket.Matchups);
                Assert.Equal(CombatBalanceConstants.MatchupsPerLevel, bracket.Matchups.Count);

                foreach (var matchup in bracket.Matchups)
                {
                    Assert.False(string.IsNullOrWhiteSpace(matchup.Matchup));
                    Assert.False(string.IsNullOrWhiteSpace(matchup.SideA));
                    Assert.False(string.IsNullOrWhiteSpace(matchup.SideB));
                    Assert.False(string.IsNullOrWhiteSpace(matchup.Winner));
                }
            }
        }
    }

    [Fact]
    public async Task GetCombatBalance_NoToken_Returns401()
    {
        // Arrange
        var url = TestConstants.Urls.CombatBalanceWith(new[] { 10 }, samples: FastSamples);

        // Act
        var response = await Client.GetAsync(url);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetCombatBalance_PlayerRole_Returns403()
    {
        // Arrange
        var (_, _, playerAccessToken, _) = await RegisterAndLoginUserAsync();
        var playerClient = CreateAuthenticatedClient(playerAccessToken);
        var url = TestConstants.Urls.CombatBalanceWith(new[] { 10 }, samples: FastSamples);

        // Act
        var response = await playerClient.GetAsync(url);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetCombatBalance_TesterRole_Returns403()
    {
        // Arrange
        var (_, _, testerAccessToken, _) = await CreateUserWithRoleAsync(AppRoles.Tester);
        var testerClient = CreateAuthenticatedClient(testerAccessToken);
        var url = TestConstants.Urls.CombatBalanceWith(new[] { 10 }, samples: FastSamples);

        // Act
        var response = await testerClient.GetAsync(url);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetCombatBalance_NoLevels_Returns400()
    {
        // Arrange
        var adminClient = await CreateAdminClientAsync();
        var url = TestConstants.Urls.CombatBalanceWith(levels: null, samples: FastSamples);

        // Act
        var response = await adminClient.GetAsync(url);

        // Assert
        await AssertValidationProblemAsync(response);
    }

    [Fact]
    public async Task GetCombatBalance_LevelBelowMinimum_Returns400()
    {
        // Arrange
        var adminClient = await CreateAdminClientAsync();
        var url = TestConstants.Urls.CombatBalanceWith(new[] { 0 }, samples: FastSamples);

        // Act
        var response = await adminClient.GetAsync(url);

        // Assert
        await AssertValidationProblemAsync(response);
    }

    [Fact]
    public async Task GetCombatBalance_LevelAboveMaximum_Returns400()
    {
        // Arrange
        var adminClient = await CreateAdminClientAsync();
        var url = TestConstants.Urls.CombatBalanceWith(new[] { 501 }, samples: FastSamples);

        // Act
        var response = await adminClient.GetAsync(url);

        // Assert
        await AssertValidationProblemAsync(response);
    }

    [Fact]
    public async Task GetCombatBalance_SamplesBelowMinimum_Returns400()
    {
        // Arrange
        var adminClient = await CreateAdminClientAsync();
        var url = TestConstants.Urls.CombatBalanceWith(new[] { 10 }, samples: 0);

        // Act
        var response = await adminClient.GetAsync(url);

        // Assert
        await AssertValidationProblemAsync(response);
    }

    [Fact]
    public async Task GetCombatBalance_SamplesAboveMaximum_Returns400()
    {
        // Arrange
        var adminClient = await CreateAdminClientAsync();
        var url = TestConstants.Urls.CombatBalanceWith(new[] { 10 }, samples: 201);

        // Act
        var response = await adminClient.GetAsync(url);

        // Assert
        await AssertValidationProblemAsync(response);
    }

    [Fact]
    public async Task GetCombatBalance_TooManyLevels_Returns400()
    {
        // Arrange
        var adminClient = await CreateAdminClientAsync();
        var levels = Enumerable.Range(1, 21).ToArray();
        var url = TestConstants.Urls.CombatBalanceWith(levels, samples: FastSamples);

        // Act
        var response = await adminClient.GetAsync(url);

        // Assert
        await AssertValidationProblemAsync(response);
    }

    [Fact]
    public async Task GetCombatBalance_SameSeed_ReturnsIdenticalReports()
    {
        // Arrange
        var adminClient = await CreateAdminClientAsync();
        const int seed = 4242;
        var url = TestConstants.Urls.CombatBalanceWith(new[] { 10, 50 }, samples: FastSamples, seed: seed);

        // Act
        var firstResponse = await adminClient.GetAsync(url);
        var secondResponse = await adminClient.GetAsync(url);

        // Assert
        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, secondResponse.StatusCode);

        var firstJson = await firstResponse.Content.ReadAsStringAsync();
        var secondJson = await secondResponse.Content.ReadAsStringAsync();
        Assert.Equal(firstJson, secondJson);
    }

    [Fact]
    public async Task GetCombatBalance_WithRankF_ProducesWeakerEnemyVsRankC()
    {
        // Arrange
        var adminClient = await CreateAdminClientAsync();
        const int seed = 42;
        var cRankUrl = TestConstants.Urls.CombatBalanceUrlWith(
            new[] { 10 }, samples: 50, seed: seed, rank: "C");
        var fRankUrl = TestConstants.Urls.CombatBalanceUrlWith(
            new[] { 10 }, samples: 50, seed: seed, rank: "F");

        // Act
        var cResponse = await adminClient.GetAsync(cRankUrl);
        var fResponse = await adminClient.GetAsync(fRankUrl);

        // Assert
        Assert.Equal(HttpStatusCode.OK, cResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, fResponse.StatusCode);

        var cReport = await cResponse.Content.ReadFromJsonAsync<CombatBalanceReportResponseDto>(JsonOptions);
        var fReport = await fResponse.Content.ReadFromJsonAsync<CombatBalanceReportResponseDto>(JsonOptions);
        Assert.NotNull(cReport);
        Assert.NotNull(fReport);

        var cWarriorVsEnemy = FindWarriorVsEnemy(cReport, QuestRank.C);
        var fWarriorVsEnemy = FindWarriorVsEnemy(fReport, QuestRank.F);
        Assert.True(
            fWarriorVsEnemy.AvgWinnerHpRemainingPct > cWarriorVsEnemy.AvgWinnerHpRemainingPct,
            $"F rank winner-HP% {fWarriorVsEnemy.AvgWinnerHpRemainingPct} must exceed C rank {cWarriorVsEnemy.AvgWinnerHpRemainingPct}");
    }

    [Fact]
    public async Task GetCombatBalance_WithRankS_KeepsEnemyCompetitiveVsRankC()
    {
        // Arrange
        var adminClient = await CreateAdminClientAsync();
        const int seed = 42;
        var cRankUrl = TestConstants.Urls.CombatBalanceUrlWith(
            new[] { 10 }, samples: 50, seed: seed, rank: "C");
        var sRankUrl = TestConstants.Urls.CombatBalanceUrlWith(
            new[] { 10 }, samples: 50, seed: seed, rank: "S");

        // Act
        var cResponse = await adminClient.GetAsync(cRankUrl);
        var sResponse = await adminClient.GetAsync(sRankUrl);

        // Assert
        Assert.Equal(HttpStatusCode.OK, cResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, sResponse.StatusCode);

        var cReport = await cResponse.Content.ReadFromJsonAsync<CombatBalanceReportResponseDto>(JsonOptions);
        var sReport = await sResponse.Content.ReadFromJsonAsync<CombatBalanceReportResponseDto>(JsonOptions);
        Assert.NotNull(cReport);
        Assert.NotNull(sReport);

        var cWarriorVsEnemy = FindWarriorVsEnemy(cReport, QuestRank.C);
        var sWarriorVsEnemy = FindWarriorVsEnemy(sReport, QuestRank.S);
        Assert.True(
            sWarriorVsEnemy.AvgWinnerHpRemainingPct < cWarriorVsEnemy.AvgWinnerHpRemainingPct,
            $"S rank winner-HP% {sWarriorVsEnemy.AvgWinnerHpRemainingPct} must be below C rank {cWarriorVsEnemy.AvgWinnerHpRemainingPct}");
    }

    [Fact]
    public async Task GetCombatBalance_WithUnparseableRank_ModelBinderReturns400()
    {
        // Arrange
        var adminClient = await CreateAdminClientAsync();
        var url = TestConstants.Urls.CombatBalanceUrlWith(
            new[] { 10 }, samples: FastSamples, seed: null, rank: "Z");

        // Act
        var response = await adminClient.GetAsync(url);

        // Assert — ASP.NET model binder rejects unparseable enum values before the validator runs.
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetCombatBalance_WithTwoRanks_ReturnsTwoBracketsInOrder()
    {
        // Arrange
        var adminClient = await CreateAdminClientAsync();
        var url = TestConstants.Urls.CombatBalanceUrlWith(
            new[] { 10 }, samples: FastSamples, seed: null, ranks: new[] { "F", "S" });

        // Act
        var response = await adminClient.GetAsync(url);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var report = await response.Content.ReadFromJsonAsync<CombatBalanceReportResponseDto>(JsonOptions);
        Assert.NotNull(report);
        Assert.NotNull(report.RankBrackets);
        Assert.Equal(2, report.RankBrackets.Count);
        Assert.Equal(QuestRank.F, report.RankBrackets[0].Rank);
        Assert.Equal(QuestRank.S, report.RankBrackets[1].Rank);
    }

    private static MatchupReportResponseDto FindWarriorVsEnemy(
        CombatBalanceReportResponseDto report, QuestRank rank)
    {
        var rankBracket = report.RankBrackets.Single(rb => rb.Rank == rank);
        var bracket = rankBracket.Brackets.Single(b => b.Level == 10);
        return bracket.Matchups.Single(m => m.SideA == "Warrior" && m.SideB == "EnemyWarrior");
    }

    private static async Task AssertValidationProblemAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetailsResponse>(JsonOptions);
        Assert.NotNull(problem);
        Assert.Equal((int)HttpStatusCode.BadRequest, problem.Status);
        Assert.NotNull(problem.Errors);
        Assert.NotEmpty(problem.Errors);
    }
}
