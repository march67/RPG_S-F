namespace BackBase.API.IntegrationTests.Combat;

using BackBase.Domain.Constants;
using BackBase.Domain.Enums;
using BackBase.Domain.Services;
using BackBase.Domain.ValueObjects;
using Xunit.Abstractions;
using DomainCharacter = BackBase.Domain.Entities.Character;

/// <summary>
/// Onboarding sanity check for the Mage class — same contract as <see cref="NakedWarriorBaselineTests"/>:
/// a brand-new Mage must be able to take on a rank F enemy the moment they hit "Create".
/// If a future rebalance bumps F above the Mage's starter baseline, this test screams before
/// it reaches players.
/// </summary>
[Trait("Category", "Integration")]
public sealed class NakedMageBaselineTests
{
    private const int Samples = 50;
    private const int SeedBase = 424242;
    private const int FightSeedOffset = 1_000_000;
    private const string MageName = "NakedMage";
    // Calibrated against L1 naked baseline run on 2026-06-18: observed 60% win rate.
    // Mage starts L1 with HP=7 (lowest of the 3 classes), so a tighter floor would be brittle.
    // Floor is set 5 percentage points below observed to catch real regressions while tolerating
    // normal seed-driven drift; AB#805 follow-up should iterate on L1 Mage survivability.
    private const double RankFWinRateFloor = 55.0;
    private const int DiagnosticLevel = 10;
    private const int DiagnosticLevelHigh = 100;

    private readonly ITestOutputHelper _output;

    public NakedMageBaselineTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void NakedMage_Level1_BeatsRankF_AtLeastFloor()
    {
        var mage = BuildNakedMageSnapshot();
        var result = SimulateMatchup(mage, enemyLevel: 1, QuestRank.F);

        _output.WriteLine(FormatLine(mage.Level, QuestRank.F, result));
        Assert.True(
            result.WinRate >= RankFWinRateFloor,
            $"Naked mage L1 must beat Rank F L1 at >= {RankFWinRateFloor:F1}% — actual {result.WinRate:F1}%.");
    }

    [Theory]
    [InlineData(QuestRank.E)]
    [InlineData(QuestRank.D)]
    public void NakedMage_Level1_VsRank_LogOnly(QuestRank rank)
    {
        // Diagnostic only: no assertion. Captures empirical baseline for the next rebalance.
        var mage = BuildNakedMageSnapshot();
        var result = SimulateMatchup(mage, enemyLevel: 1, rank);
        _output.WriteLine(FormatLine(mage.Level, rank, result));
    }

    [Theory]
    [InlineData(QuestRank.F)]
    [InlineData(QuestRank.E)]
    [InlineData(QuestRank.D)]
    [InlineData(QuestRank.C)]
    [InlineData(QuestRank.B)]
    [InlineData(QuestRank.A)]
    public void NakedMage_Level10_AllocatedAttributes_VsRank_LogOnly(QuestRank rank)
    {
        // Diagnostic only: a L10 mage who spent the tuning-budget attribute points
        // (7 primary / 5 secondary per level — CombatBalanceConstants) but never equipped
        // an item. Captures the empirical curve from F up to A at the same level.
        var mage = BuildNakedMageSnapshotAtLevel(DiagnosticLevel);
        var result = SimulateMatchup(mage, enemyLevel: DiagnosticLevel, rank);
        _output.WriteLine(FormatLine(mage.Level, rank, result));
    }

    [Theory]
    [InlineData(QuestRank.F)]
    [InlineData(QuestRank.E)]
    [InlineData(QuestRank.D)]
    [InlineData(QuestRank.C)]
    [InlineData(QuestRank.B)]
    [InlineData(QuestRank.A)]
    public void NakedMage_Level100_AllocatedAttributes_VsRank_LogOnly(QuestRank rank)
    {
        // Diagnostic only: same setup as the L10 theory but at L100. Captures the empirical
        // F-to-A curve at the level cap with no gear — armor% and crit% must stay zero since
        // both come exclusively from equipment in this model.
        var mage = BuildNakedMageSnapshotAtLevel(DiagnosticLevelHigh);
        Assert.Equal(0, mage.ArmorPercent);
        Assert.Equal(0, mage.CritChancePercent);

        var result = SimulateMatchup(mage, enemyLevel: DiagnosticLevelHigh, rank);
        _output.WriteLine(FormatLine(mage.Level, rank, result));
    }

    private static MatchupSummary SimulateMatchup(CombatantSnapshot mage, int enemyLevel, QuestRank rank)
    {
        var wins = 0;
        long roundsSum = 0;
        var winnerHpPercentSum = 0.0;

        for (var i = 0; i < Samples; i++)
        {
            var enemy = EnemyLoadoutFactory.Build(
                level: enemyLevel,
                rank: rank,
                characterClass: CharacterClass.Mage,
                rng: new SeededRandomSource(SeedBase + i),
                name: $"Rank{rank}_L{enemyLevel}_{i}");

            var fightRng = new SeededRandomSource(SeedBase + FightSeedOffset + i);
            var combat = CombatEngine.Resolve(mage, enemy, fightRng);

            var mageWon = combat.WinnerId == mage.Id;
            if (mageWon)
                wins++;

            var winner = mageWon ? mage : enemy;
            var winnerHp = ReplayWinnerHp(combat, mage, enemy, winner);
            winnerHpPercentSum += winnerHp * 100.0 / winner.MaxHp;
            roundsSum += combat.Turns.Count;
        }

        return new MatchupSummary(
            mage,
            WinRate: wins * 100.0 / Samples,
            AvgRounds: roundsSum / (double)Samples,
            AvgWinnerHpPercent: winnerHpPercentSum / Samples);
    }

    private static CombatantSnapshot BuildNakedMageSnapshot()
    {
        // Character.Create seeds Level=1 and StrengthLevel/AgilityLevel/IntelligenceLevel/CritChanceLevel=1
        // -- see Domain/Entities/Character.cs. With no items added, GetEquipmentBonuses() returns
        // EquipmentBonuses.Empty (unarmed weapon damage 3-5, all other bonuses 0).
        var character = DomainCharacter.Create(
            name: MageName,
            characterClass: CharacterClass.Mage,
            userId: Guid.NewGuid(),
            utcNow: DateTime.UtcNow);

        return CombatantSnapshot.FromCharacter(character);
    }

    private static CombatantSnapshot BuildNakedMageSnapshotAtLevel(int level)
    {
        // Mirrors RepresentativeLoadoutFactory.BoughtLevels math: 1 + N * (level - 1)
        // routed to the Mage's primary attribute (Intelligence). No items, so every
        // item-bonus input is 0 and weapon damage falls back to the unarmed range
        // from EquipmentBonuses.Empty.
        var primaryBoughtLevels = 1 + CombatBalanceConstants.PrimaryAttributePointsPerLevel * (level - 1);
        var secondaryBoughtLevels = 1 + CombatBalanceConstants.SecondaryAttributePointsPerLevel * (level - 1);

        var strengthLevel = secondaryBoughtLevels;
        var agilityLevel = secondaryBoughtLevels;
        var intelligenceLevel = primaryBoughtLevels;

        var (strength, agility, intelligence) = CharacterStatsCalculator.ResolveAttributes(
            CharacterClass.Mage,
            strengthLevel,
            agilityLevel,
            intelligenceLevel);

        var mainStat = CharacterStatsCalculator.ResolveMainStat(
            CharacterClass.Mage, strength, agility, intelligence);

        var maxHp = CharacterStatsCalculator.CalculateHp(
            CharacterClass.Mage, level, mainStat);

        var damageRange = CharacterStatsCalculator.CalculateDamageRange(
            CharacterClass.Mage,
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

        var profile = CharacterClassDefinitions.Profiles[CharacterClass.Mage];

        var armorPercent = CharacterStatsCalculator.CalculateDefensePercent(
            CharacterClass.Mage, level, equipmentDefense: 0);

        return new CombatantSnapshot(
            Guid.NewGuid(),
            CombatantKind.Character,
            $"{MageName}L{level}",
            level,
            strength,
            agility,
            intelligence,
            maxHp,
            damageRange,
            critChancePercent,
            critDamagePercent,
            CharacterClass.Mage,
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

    private static string FormatLine(int mageLevel, QuestRank rank, MatchupSummary summary) =>
        $"Naked Mage L{mageLevel} vs Rank {rank} L{mageLevel} | winrate={summary.WinRate:F1}% | "
        + $"avgRounds={summary.AvgRounds:F2} | avgWinnerHp%={summary.AvgWinnerHpPercent:F1}% | "
        + $"mage[STR={summary.Mage.Strength} AGI={summary.Mage.Agility} INT={summary.Mage.Intelligence} "
        + $"HP={summary.Mage.MaxHp} dmg=[{summary.Mage.DamageRange.Min}-{summary.Mage.DamageRange.Max}] "
        + $"armor%={summary.Mage.ArmorPercent} crit%={summary.Mage.CritChancePercent}]";

    private sealed record MatchupSummary(
        CombatantSnapshot Mage,
        double WinRate,
        double AvgRounds,
        double AvgWinnerHpPercent);
}
