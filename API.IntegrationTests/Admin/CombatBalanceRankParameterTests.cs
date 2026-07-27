namespace BackBase.API.IntegrationTests.Admin;

using System.Net;
using System.Net.Http.Json;
using BackBase.API.DTOs;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Domain.Enums;

/// <summary>
/// AB#798 — the admin combat-balance endpoint exposes a rank dimension. Caller passes
/// <c>?ranks=F&amp;ranks=S</c> to receive only those rank brackets in the requested order;
/// omitting the parameter expands to all 7 ranks; invalid values return 400.
/// </summary>
[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class CombatBalanceRankParameterTests : IntegrationTestBase
{
    private const int FastSamples = 5;
    private const int AllRanksCount = 7;

    public CombatBalanceRankParameterTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task GetCombatBalance_NoRanksParam_ReturnsAllSevenRanks()
    {
        // Arrange
        var adminClient = await CreateAdminClientAsync();
        var url = TestConstants.Urls.CombatBalanceWith(new[] { 10 }, samples: FastSamples);

        // Act
        var response = await adminClient.GetAsync(url);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var report = await response.Content.ReadFromJsonAsync<CombatBalanceReportResponseDto>(JsonOptions);
        Assert.NotNull(report);
        Assert.Equal(AllRanksCount, report.RankBrackets.Count);
    }

    [Fact]
    public async Task GetCombatBalance_TwoRanksParam_ReturnsBracketsInRequestedOrder()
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
        Assert.Equal(2, report.RankBrackets.Count);
        Assert.Equal(QuestRank.F, report.RankBrackets[0].Rank);
        Assert.Equal(QuestRank.S, report.RankBrackets[1].Rank);
    }

    [Fact]
    public async Task GetCombatBalance_InvalidRankValue_Returns400()
    {
        // Arrange
        var adminClient = await CreateAdminClientAsync();
        var url = TestConstants.Urls.CombatBalanceUrlWith(
            new[] { 10 }, samples: FastSamples, seed: null, ranks: new[] { "Z" });

        // Act
        var response = await adminClient.GetAsync(url);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetCombatBalance_SingleRankParam_ReturnsOneBracket()
    {
        // Arrange
        var adminClient = await CreateAdminClientAsync();
        var url = TestConstants.Urls.CombatBalanceUrlWith(
            new[] { 10 }, samples: FastSamples, seed: null, ranks: new[] { "C" });

        // Act
        var response = await adminClient.GetAsync(url);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var report = await response.Content.ReadFromJsonAsync<CombatBalanceReportResponseDto>(JsonOptions);
        Assert.NotNull(report);
        Assert.Single(report.RankBrackets);
        Assert.Equal(QuestRank.C, report.RankBrackets[0].Rank);
    }
}
