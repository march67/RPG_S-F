namespace BackBase.API.IntegrationTests.Admin;

using BackBase.Application.Constants;
using BackBase.Application.Queries.GetCombatBalanceReport;
using BackBase.Domain.Enums;

[Trait("Category", "Unit")]
public sealed class GetCombatBalanceReportQueryValidatorTests
{
    [Fact]
    public async Task Validate_RanksContainsOutOfEnumValue_FailsWithRankInvalid()
    {
        // Arrange
        var validator = new GetCombatBalanceReportQueryValidator();
        var query = new GetCombatBalanceReportQuery(
            Levels: new[] { 10 },
            Samples: 5,
            Seed: null,
            Ranks: new[] { QuestRank.F, (QuestRank)999 });

        // Act
        var result = await validator.ValidateAsync(query);

        // Assert
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.ErrorMessage == CombatBalanceErrorMessages.RankInvalid);
    }

    [Fact]
    public async Task Validate_RanksNull_PassesRankRule()
    {
        // Arrange
        var validator = new GetCombatBalanceReportQueryValidator();
        var query = new GetCombatBalanceReportQuery(
            Levels: new[] { 10 },
            Samples: 5,
            Seed: null,
            Ranks: null);

        // Act
        var result = await validator.ValidateAsync(query);

        // Assert
        Assert.DoesNotContain(result.Errors, e => e.ErrorMessage == CombatBalanceErrorMessages.RankInvalid);
    }

    [Fact]
    public async Task Validate_RanksEmpty_PassesRankRule()
    {
        // Arrange
        var validator = new GetCombatBalanceReportQueryValidator();
        var query = new GetCombatBalanceReportQuery(
            Levels: new[] { 10 },
            Samples: 5,
            Seed: null,
            Ranks: Array.Empty<QuestRank>());

        // Act
        var result = await validator.ValidateAsync(query);

        // Assert
        Assert.DoesNotContain(result.Errors, e => e.ErrorMessage == CombatBalanceErrorMessages.RankInvalid);
    }

    [Fact]
    public async Task Validate_RanksAllValid_PassesRankRule()
    {
        // Arrange
        var validator = new GetCombatBalanceReportQueryValidator();
        var query = new GetCombatBalanceReportQuery(
            Levels: new[] { 10 },
            Samples: 5,
            Seed: null,
            Ranks: new[] { QuestRank.F, QuestRank.C, QuestRank.S });

        // Act
        var result = await validator.ValidateAsync(query);

        // Assert
        Assert.DoesNotContain(result.Errors, e => e.ErrorMessage == CombatBalanceErrorMessages.RankInvalid);
    }

    [Fact]
    public async Task Validate_TooManyRanks_FailsWithTooManyRanks()
    {
        // Arrange — 8 entries exceeds the 7-rank ceiling.
        var validator = new GetCombatBalanceReportQueryValidator();
        var query = new GetCombatBalanceReportQuery(
            Levels: new[] { 10 },
            Samples: 5,
            Seed: null,
            Ranks: new[]
            {
                QuestRank.F, QuestRank.E, QuestRank.D, QuestRank.C,
                QuestRank.B, QuestRank.A, QuestRank.S, QuestRank.F
            });

        // Act
        var result = await validator.ValidateAsync(query);

        // Assert
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.ErrorMessage == CombatBalanceErrorMessages.TooManyRanks);
    }
}
