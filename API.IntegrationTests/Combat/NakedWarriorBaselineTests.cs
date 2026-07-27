namespace BackBase.API.IntegrationTests.Combat;

using BackBase.Domain.Constants;
using BackBase.Domain.Enums;
using BackBase.Domain.Services;
using BackBase.Domain.ValueObjects;
using Xunit.Abstractions;
using DomainCharacter = BackBase.Domain.Entities.Character;

/// <summary>
/// Onboarding sanity check: a brand-new character must be able to take on a rank F enemy
/// the moment they hit "Create". If a future rebalance bumps F above the player's starter
/// baseline, this test screams before it reaches players.
/// </summary>
[Trait("Category", "Integration")]
public sealed class NakedWarriorBaselineTests
{
    private const int Samples = 50;
    private const int SeedBase = 424242;
    private const int FightSeedOffset = 1_000_000;
    private const string WarriorName = "NakedWarrior";
    private const double RankFWinRateFloor = 95.0;
    private const int DiagnosticLevel = 10;
    private const int DiagnosticLevelHigh = 100;

    private readonly ITestOutputHelper _output;

    public NakedWarriorBaselineTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void NakedWarrior_Level1_BeatsRankF_AtLeast95Percent()
    {
        var warrior = BuildNakedWarriorSnapshot();
        var result = SimulateMatchup(warrior, enemyLevel: 1, QuestRank.F);

        _output.WriteLine(FormatLine(warrior.Level, QuestRank.F, result));
        Assert.True(
            result.WinRate >= RankFWinRateFloor,
            $"Naked warrior L1 must beat Rank F L1 at >= {RankFWinRateFloor}% — actual {result.WinRate:F1}%.");
    }

    [Theory]
    [InlineData(QuestRank.E)]
    [InlineData(QuestRank.D)]
    public void NakedWarrior_Level1_VsRank_LogOnly(QuestRank rank)
    {
        // Diagnostic only: no assertion. Captures empirical baseline for the next rebalance.
        var warrior = BuildNakedWarriorSnapshot();
        var result = SimulateMatchup(warrior, enemyLevel: 1, rank);
        _output.WriteLine(FormatLine(warrior.Level, rank, result));
    }

    [Theory]
    [InlineData(QuestRank.F)]
    [InlineData(QuestRank.E)]
    [InlineData(QuestRank.D)]
    [InlineData(QuestRank.C)]
    [InlineData(QuestRank.B)]
    [InlineData(QuestRank.A)]
    public void NakedWarrior_Level10_AllocatedAttributes_VsRank_LogOnly(QuestRank rank)
    {
        // Diagnostic only: a L10 warrior who spent the tuning-budget attribute points
        // (7 primary / 5 secondary per level — CombatBalanceConstants) but never equipped
        // an item. Captures the empirical curve from F up to A at the same level.
        var warrior = BuildNakedWarriorSnapshotAtLevel(DiagnosticLevel);
        var result = SimulateMatchup(warrior, enemyLevel: DiagnosticLevel, rank);
        _output.WriteLine(FormatLine(warrior.Level, rank, result));
    }

    [Theory]
    [InlineData(QuestRank.F)]
    [InlineData(QuestRank.E)]
    [InlineData(QuestRank.D)]
    [InlineData(QuestRank.C)]
    [InlineData(QuestRank.B)]
    [InlineData(QuestRank.A)]
    public void NakedWarrior_Level100_AllocatedAttributes_VsRank_LogOnly(QuestRank rank)
    {
        // Diagnostic only: same setup as the L10 theory but at L100. Captures the empirical
        // F-to-A curve at the level cap with no gear — armor% and crit% must stay zero since
        // both come exclusively from equipment in this model.
        var warrior = BuildNakedWarriorSnapshotAtLevel(DiagnosticLevelHigh);
        Assert.Equal(0, warrior.ArmorPercent);
        Assert.Equal(0, warrior.CritChancePercent);

        var result = SimulateMatchup(warrior, enemyLevel: DiagnosticLevelHigh, rank);
        _output.WriteLine(FormatLine(warrior.Level, rank, result));
    }

    private static MatchupSummary SimulateMatchup(CombatantSnapshot warrior, int enemyLevel, QuestRank rank)
    {
        var wins = 0;
        long roundsSum = 0;
        var winnerHpPercentSum = 0.0;

        for (var i = 0; i < Samples; i++)
        {
            var enemy = EnemyLoadoutFactory.Build(
                level: enemyLevel,
                rank: rank,
                characterClass: CharacterClass.Warrior,
                rng: new SeededRandomSource(SeedBase + i),
                name: $"Rank{rank}_L{enemyLevel}_{i}");

            var fightRng = new SeededRandomSource(SeedBase + FightSeedOffset + i);
            var combat = CombatEngine.Resolve(warrior, enemy, fightRng);

            var warriorWon = combat.WinnerId == warrior.Id;
            if (warriorWon)
                wins++;

            var winner = warriorWon ? warrior : enemy;
            var winnerHp = ReplayWinnerHp(combat, warrior, enemy, winner);
            winnerHpPercentSum += winnerHp * 100.0 / winner.MaxHp;
            roundsSum += combat.Turns.Count;
        }

        return new MatchupSummary(
            warrior,
            WinRate: wins * 100.0 / Samples,
            AvgRounds: roundsSum / (double)Samples,
            AvgWinnerHpPercent: winnerHpPercentSum / Samples);
    }

    private static CombatantSnapshot BuildNakedWarriorSnapshot()
    {
        // Character.Create seeds Level=1 and StrengthLevel/AgilityLevel/IntelligenceLevel/CritChanceLevel=1
        // -- see Domain/Entities/Character.cs:71-75. With no items added, GetEquipmentBonuses() returns
        // EquipmentBonuses.Empty (unarmed weapon damage 3-5, all other bonuses 0).
        var character = DomainCharacter.Create(
            name: WarriorName,
            characterClass: CharacterClass.Warrior,
            userId: Guid.NewGuid(),
            utcNow: DateTime.UtcNow);

        return CombatantSnapshot.FromCharacter(character);
    }

    private static CombatantSnapshot BuildNakedWarriorSnapshotAtLevel(int level)
    {
        // Mirrors RepresentativeLoadoutFactory.BoughtLevels math: 1 + N * (level - 1)
        // for primary (Strength on Warrior) and secondary attributes. No items, so
        // every item-bonus input is 0 and weapon damage falls back to the unarmed
        // range from EquipmentBonuses.Empty.
        var primaryBoughtLevels = 1 + CombatBalanceConstants.PrimaryAttributePointsPerLevel * (level - 1);
        var secondaryBoughtLevels = 1 + CombatBalanceConstants.SecondaryAttributePointsPerLevel * (level - 1);

        var strengthLevel = primaryBoughtLevels;
        var agilityLevel = secondaryBoughtLevels;
        var intelligenceLevel = secondaryBoughtLevels;

        var (strength, agility, intelligence) = CharacterStatsCalculator.ResolveAttributes(
            CharacterClass.Warrior,
            strengthLevel,
            agilityLevel,
            intelligenceLevel);

        var mainStat = CharacterStatsCalculator.ResolveMainStat(
            CharacterClass.Warrior, strength, agility, intelligence);

        var maxHp = CharacterStatsCalculator.CalculateHp(
            CharacterClass.Warrior, level, mainStat);

        var damageRange = CharacterStatsCalculator.CalculateDamageRange(
            CharacterClass.Warrior,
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

        var profile = CharacterClassDefinitions.Profiles[CharacterClass.Warrior];

        var armorPercent = CharacterStatsCalculator.CalculateDefensePercent(
            CharacterClass.Warrior, level, equipmentDefense: 0);

        return new CombatantSnapshot(
            Guid.NewGuid(),
            CombatantKind.Character,
            $"{WarriorName}L{level}",
            level,
            strength,
            agility,
            intelligence,
            maxHp,
            damageRange,
            critChancePercent,
            critDamagePercent,
            CharacterClass.Warrior,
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

    private static string FormatLine(int warriorLevel, QuestRank rank, MatchupSummary summary) =>
        $"Naked Warrior L{warriorLevel} vs Rank {rank} L{warriorLevel} | winrate={summary.WinRate:F1}% | "
        + $"avgRounds={summary.AvgRounds:F2} | avgWinnerHp%={summary.AvgWinnerHpPercent:F1}% | "
        + $"warrior[STR={summary.Warrior.Strength} AGI={summary.Warrior.Agility} INT={summary.Warrior.Intelligence} "
        + $"HP={summary.Warrior.MaxHp} dmg=[{summary.Warrior.DamageRange.Min}-{summary.Warrior.DamageRange.Max}] "
        + $"armor%={summary.Warrior.ArmorPercent} crit%={summary.Warrior.CritChancePercent}]";

    private sealed record MatchupSummary(
        CombatantSnapshot Warrior,
        double WinRate,
        double AvgRounds,
        double AvgWinnerHpPercent);
}
