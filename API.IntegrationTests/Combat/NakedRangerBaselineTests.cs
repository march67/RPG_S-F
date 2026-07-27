namespace BackBase.API.IntegrationTests.Combat;

using BackBase.Domain.Constants;
using BackBase.Domain.Enums;
using BackBase.Domain.Services;
using BackBase.Domain.ValueObjects;
using Xunit.Abstractions;
using DomainCharacter = BackBase.Domain.Entities.Character;

/// <summary>
/// Onboarding sanity check for the Ranger class — same contract as <see cref="NakedWarriorBaselineTests"/>:
/// a brand-new Ranger must be able to take on a rank F enemy the moment they hit "Create".
/// If a future rebalance bumps F above the Ranger's starter baseline, this test screams before
/// it reaches players.
/// </summary>
[Trait("Category", "Integration")]
public sealed class NakedRangerBaselineTests
{
    private const int Samples = 50;
    private const int SeedBase = 424242;
    private const int FightSeedOffset = 1_000_000;
    private const string RangerName = "NakedRanger";
    // Calibrated against L1 naked baseline run on 2026-06-18: observed 94% win rate.
    // Floor is set ~9 percentage points below observed to tolerate normal seed-driven drift
    // while still catching meaningful regressions.
    private const double RankFWinRateFloor = 85.0;
    private const int DiagnosticLevel = 10;
    private const int DiagnosticLevelHigh = 100;

    private readonly ITestOutputHelper _output;

    public NakedRangerBaselineTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void NakedRanger_Level1_BeatsRankF_AtLeastFloor()
    {
        var ranger = BuildNakedRangerSnapshot();
        var result = SimulateMatchup(ranger, enemyLevel: 1, QuestRank.F);

        _output.WriteLine(FormatLine(ranger.Level, QuestRank.F, result));
        Assert.True(
            result.WinRate >= RankFWinRateFloor,
            $"Naked ranger L1 must beat Rank F L1 at >= {RankFWinRateFloor:F1}% — actual {result.WinRate:F1}%.");
    }

    [Theory]
    [InlineData(QuestRank.E)]
    [InlineData(QuestRank.D)]
    public void NakedRanger_Level1_VsRank_LogOnly(QuestRank rank)
    {
        // Diagnostic only: no assertion. Captures empirical baseline for the next rebalance.
        var ranger = BuildNakedRangerSnapshot();
        var result = SimulateMatchup(ranger, enemyLevel: 1, rank);
        _output.WriteLine(FormatLine(ranger.Level, rank, result));
    }

    [Theory]
    [InlineData(QuestRank.F)]
    [InlineData(QuestRank.E)]
    [InlineData(QuestRank.D)]
    [InlineData(QuestRank.C)]
    [InlineData(QuestRank.B)]
    [InlineData(QuestRank.A)]
    public void NakedRanger_Level10_AllocatedAttributes_VsRank_LogOnly(QuestRank rank)
    {
        // Diagnostic only: a L10 ranger who spent the tuning-budget attribute points
        // (7 primary / 5 secondary per level — CombatBalanceConstants) but never equipped
        // an item. Captures the empirical curve from F up to A at the same level.
        var ranger = BuildNakedRangerSnapshotAtLevel(DiagnosticLevel);
        var result = SimulateMatchup(ranger, enemyLevel: DiagnosticLevel, rank);
        _output.WriteLine(FormatLine(ranger.Level, rank, result));
    }

    [Theory]
    [InlineData(QuestRank.F)]
    [InlineData(QuestRank.E)]
    [InlineData(QuestRank.D)]
    [InlineData(QuestRank.C)]
    [InlineData(QuestRank.B)]
    [InlineData(QuestRank.A)]
    public void NakedRanger_Level100_AllocatedAttributes_VsRank_LogOnly(QuestRank rank)
    {
        // Diagnostic only: same setup as the L10 theory but at L100. Captures the empirical
        // F-to-A curve at the level cap with no gear — armor% and crit% must stay zero since
        // both come exclusively from equipment in this model.
        var ranger = BuildNakedRangerSnapshotAtLevel(DiagnosticLevelHigh);
        Assert.Equal(0, ranger.ArmorPercent);
        Assert.Equal(0, ranger.CritChancePercent);

        var result = SimulateMatchup(ranger, enemyLevel: DiagnosticLevelHigh, rank);
        _output.WriteLine(FormatLine(ranger.Level, rank, result));
    }

    private static MatchupSummary SimulateMatchup(CombatantSnapshot ranger, int enemyLevel, QuestRank rank)
    {
        var wins = 0;
        long roundsSum = 0;
        var winnerHpPercentSum = 0.0;

        for (var i = 0; i < Samples; i++)
        {
            var enemy = EnemyLoadoutFactory.Build(
                level: enemyLevel,
                rank: rank,
                characterClass: CharacterClass.Ranger,
                rng: new SeededRandomSource(SeedBase + i),
                name: $"Rank{rank}_L{enemyLevel}_{i}");

            var fightRng = new SeededRandomSource(SeedBase + FightSeedOffset + i);
            var combat = CombatEngine.Resolve(ranger, enemy, fightRng);

            var rangerWon = combat.WinnerId == ranger.Id;
            if (rangerWon)
                wins++;

            var winner = rangerWon ? ranger : enemy;
            var winnerHp = ReplayWinnerHp(combat, ranger, enemy, winner);
            winnerHpPercentSum += winnerHp * 100.0 / winner.MaxHp;
            roundsSum += combat.Turns.Count;
        }

        return new MatchupSummary(
            ranger,
            WinRate: wins * 100.0 / Samples,
            AvgRounds: roundsSum / (double)Samples,
            AvgWinnerHpPercent: winnerHpPercentSum / Samples);
    }

    private static CombatantSnapshot BuildNakedRangerSnapshot()
    {
        // Character.Create seeds Level=1 and StrengthLevel/AgilityLevel/IntelligenceLevel/CritChanceLevel=1
        // -- see Domain/Entities/Character.cs. With no items added, GetEquipmentBonuses() returns
        // EquipmentBonuses.Empty (unarmed weapon damage 3-5, all other bonuses 0).
        var character = DomainCharacter.Create(
            name: RangerName,
            characterClass: CharacterClass.Ranger,
            userId: Guid.NewGuid(),
            utcNow: DateTime.UtcNow);

        return CombatantSnapshot.FromCharacter(character);
    }

    private static CombatantSnapshot BuildNakedRangerSnapshotAtLevel(int level)
    {
        // Mirrors RepresentativeLoadoutFactory.BoughtLevels math: 1 + N * (level - 1)
        // routed to the Ranger's primary attribute (Agility). No items, so every
        // item-bonus input is 0 and weapon damage falls back to the unarmed range
        // from EquipmentBonuses.Empty.
        var primaryBoughtLevels = 1 + CombatBalanceConstants.PrimaryAttributePointsPerLevel * (level - 1);
        var secondaryBoughtLevels = 1 + CombatBalanceConstants.SecondaryAttributePointsPerLevel * (level - 1);

        var strengthLevel = secondaryBoughtLevels;
        var agilityLevel = primaryBoughtLevels;
        var intelligenceLevel = secondaryBoughtLevels;

        var (strength, agility, intelligence) = CharacterStatsCalculator.ResolveAttributes(
            CharacterClass.Ranger,
            strengthLevel,
            agilityLevel,
            intelligenceLevel);

        var mainStat = CharacterStatsCalculator.ResolveMainStat(
            CharacterClass.Ranger, strength, agility, intelligence);

        var maxHp = CharacterStatsCalculator.CalculateHp(
            CharacterClass.Ranger, level, mainStat);

        var damageRange = CharacterStatsCalculator.CalculateDamageRange(
            CharacterClass.Ranger,
            level,
            strength,
            agility,
            intelligence,
            EquipmentBonuses.Empty.WeaponMin,
            EquipmentBonuses.Empty.WeaponMax);

        // No CritChance attribute upgrades modeled (mirrors the L1 naked snapshot, where
        // CritChanceLevel = 1 collapses to 0 critPoints in CombatantSnapshot.Build).
        const int critPoints = 0;
        var critChancePercent = CharacterStatsCalculator.CalculateCritChancePercent(
            level, critPoints);

        var critDamagePercent = CharacterStatsCalculator.CalculateCritDamagePercent(
            level, agility, itemCritDamage: 0);

        var profile = CharacterClassDefinitions.Profiles[CharacterClass.Ranger];

        var armorPercent = CharacterStatsCalculator.CalculateDefensePercent(
            CharacterClass.Ranger, level, equipmentDefense: 0);

        return new CombatantSnapshot(
            Guid.NewGuid(),
            CombatantKind.Character,
            $"{RangerName}L{level}",
            level,
            strength,
            agility,
            intelligence,
            maxHp,
            damageRange,
            critChancePercent,
            critDamagePercent,
            CharacterClass.Ranger,
            profile.DodgeChancePercent,
            profile.PrimaryAttribute,
            armorPercent,
            profile.ArmorPierceChancePercent);
    }

    private static int ReplayWinnerHp(
        CombatResult result,
        CombatantSnapshot sideA,
        CombatantSnapshot sideB,
        CombatantSnapshot winner)
    {
        var hpById = new Dictionary<Guid, int>
        {
            [sideA.Id] = sideA.MaxHp,
            [sideB.Id] = sideB.MaxHp
        };
        foreach (var turn in result.Turns)
            hpById[turn.DefenderId] = turn.DefenderHpAfter;

        return hpById[winner.Id];
    }

    private static string FormatLine(int rangerLevel, QuestRank rank, MatchupSummary summary) =>
        $"Naked Ranger L{rangerLevel} vs Rank {rank} L{rangerLevel} | winrate={summary.WinRate:F1}% | "
        + $"avgRounds={summary.AvgRounds:F2} | avgWinnerHp%={summary.AvgWinnerHpPercent:F1}% | "
        + $"ranger[STR={summary.Ranger.Strength} AGI={summary.Ranger.Agility} INT={summary.Ranger.Intelligence} "
        + $"HP={summary.Ranger.MaxHp} dmg=[{summary.Ranger.DamageRange.Min}-{summary.Ranger.DamageRange.Max}] "
        + $"armor%={summary.Ranger.ArmorPercent} crit%={summary.Ranger.CritChancePercent}]";

    private sealed record MatchupSummary(
        CombatantSnapshot Ranger,
        double WinRate,
        double AvgRounds,
        double AvgWinnerHpPercent);
}
