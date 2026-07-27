using BackBase.Domain.Constants;
using BackBase.Domain.Enums;
using BackBase.Domain.ValueObjects;

namespace BackBase.Domain.Services;

public static class CombatBalanceSimulator
{
    private const int RoundingDigits = 1;
    // Seed stride keeps per-class enemy RNG sequences independent within a bracket:
    // each enemy class consumes the same number of NextInt draws, so striding by
    // (int)CharacterClass * 1_000_000 keeps the streams non-overlapping for any
    // bracket the simulator may run (samples * matchups stays well below the stride).
    private const int EnemyClassSeedStride = 1_000_000;
    private const string WarriorLabel = nameof(CharacterClass.Warrior);
    private const string MageLabel = nameof(CharacterClass.Mage);
    private const string RangerLabel = nameof(CharacterClass.Ranger);
    private const string EnemyWarriorLabel = "Enemy" + nameof(CharacterClass.Warrior);
    private const string EnemyMageLabel = "Enemy" + nameof(CharacterClass.Mage);
    private const string EnemyRangerLabel = "Enemy" + nameof(CharacterClass.Ranger);

    public static CombatBalanceReport Run(
        IReadOnlyList<int> levels,
        int samples,
        int seed,
        IReadOnlyList<QuestRank> ranks,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(levels);
        ArgumentNullException.ThrowIfNull(ranks);

        var rankBrackets = new List<RankBracketReport>(ranks.Count);

        for (var rankIndex = 0; rankIndex < ranks.Count; rankIndex++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var rank = ranks[rankIndex];
            var rankSeed = seed + rankIndex * CombatBalanceConstants.RankStride;
            var brackets = new List<LevelBracketReport>(levels.Count);

            for (var levelIndex = 0; levelIndex < levels.Count; levelIndex++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var level = levels[levelIndex];
                var bracketSeed = rankSeed + levelIndex * CombatBalanceConstants.MatchupsPerLevel * samples;
                brackets.Add(BuildBracket(level, samples, bracketSeed, rank));
            }

            rankBrackets.Add(new RankBracketReport(rank, brackets));
        }

        return new CombatBalanceReport(rankBrackets);
    }

    private static LevelBracketReport BuildBracket(int level, int samples, int bracketSeed, QuestRank rank)
    {
        var warrior = RepresentativeLoadoutFactory.BuildPlayer(CharacterClass.Warrior, level, WarriorLabel);
        var ranger = RepresentativeLoadoutFactory.BuildPlayer(CharacterClass.Ranger, level, RangerLabel);
        var mage = RepresentativeLoadoutFactory.BuildPlayer(CharacterClass.Mage, level, MageLabel);

        var warriorEnemy = EnemyLoadoutFactory.Build(
            level, rank, CharacterClass.Warrior,
            new SeededRandomSource(bracketSeed + (int)CharacterClass.Warrior * EnemyClassSeedStride),
            EnemyWarriorLabel);
        var mageEnemy = EnemyLoadoutFactory.Build(
            level, rank, CharacterClass.Mage,
            new SeededRandomSource(bracketSeed + (int)CharacterClass.Mage * EnemyClassSeedStride),
            EnemyMageLabel);
        var rangerEnemy = EnemyLoadoutFactory.Build(
            level, rank, CharacterClass.Ranger,
            new SeededRandomSource(bracketSeed + (int)CharacterClass.Ranger * EnemyClassSeedStride),
            EnemyRangerLabel);

        var matchups = new List<MatchupReport>(CombatBalanceConstants.MatchupsPerLevel);
        var matchupIndex = 0;

        void Add(CombatantSnapshot sideA, CombatantSnapshot sideB, string sideALabel, string sideBLabel)
        {
            var matchupSeed = bracketSeed + matchupIndex * samples;
            matchups.Add(RunMatchup(sideA, sideB, sideALabel, sideBLabel, samples, matchupSeed));
            matchupIndex++;
        }

        Add(warrior, mage, WarriorLabel, MageLabel);
        Add(warrior, ranger, WarriorLabel, RangerLabel);
        Add(mage, ranger, MageLabel, RangerLabel);

        Add(warrior, warrior, WarriorLabel, WarriorLabel);
        Add(ranger, ranger, RangerLabel, RangerLabel);
        Add(mage, mage, MageLabel, MageLabel);

        Add(warrior, warriorEnemy, WarriorLabel, EnemyWarriorLabel);
        Add(warrior, mageEnemy, WarriorLabel, EnemyMageLabel);
        Add(warrior, rangerEnemy, WarriorLabel, EnemyRangerLabel);

        return new LevelBracketReport(level, matchups);
    }

    private static MatchupReport RunMatchup(
        CombatantSnapshot sideA,
        CombatantSnapshot sideB,
        string sideALabel,
        string sideBLabel,
        int samples,
        int matchupSeed)
    {
        var sideAWins = 0;
        var sideBWins = 0;
        long winnerHpSum = 0;
        var winnerHpPercentSum = 0.0;
        long turnsSum = 0;

        for (var fightIndex = 0; fightIndex < samples; fightIndex++)
        {
            var rng = new SeededRandomSource(matchupSeed + fightIndex);
            var result = CombatEngine.Resolve(sideA, sideB, rng);

            var winnerIsSideA = result.WinnerId == sideA.Id;
            if (winnerIsSideA)
                sideAWins++;
            else
                sideBWins++;

            var winner = winnerIsSideA ? sideA : sideB;
            var winnerHp = ReplayWinnerHp(result, sideA, sideB, winner);
            winnerHpSum += winnerHp;
            winnerHpPercentSum += HpPercent(winnerHp, winner.MaxHp);
            turnsSum += result.Turns.Count;
        }

        var winRateA = WinRate(sideAWins, samples);
        var winRateB = WinRate(sideBWins, samples);
        var winnerLabel = sideAWins >= sideBWins ? sideALabel : sideBLabel;
        var avgTurns = turnsSum / (double)samples;
        var matchupLabel = sideALabel == sideBLabel
            ? $"{sideALabel} mirror"
            : $"{sideALabel} vs {sideBLabel}";

        return new MatchupReport(
            matchupLabel,
            sideALabel,
            sideBLabel,
            winnerLabel,
            Math.Round(winRateA, RoundingDigits),
            Math.Round(winRateB, RoundingDigits),
            Math.Round(winnerHpSum / (double)samples, RoundingDigits),
            Math.Round(winnerHpPercentSum / samples, RoundingDigits),
            Math.Round(RoundsFromTurns(avgTurns), RoundingDigits),
            Math.Round(avgTurns, RoundingDigits));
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

    private static double WinRate(int wins, int samples) =>
        samples == 0 ? 0 : wins * (double)GameMath.PercentScale / samples;

    private static double HpPercent(int hp, int maxHp) =>
        maxHp == 0 ? 0 : hp * (double)GameMath.PercentScale / maxHp;

    private static double RoundsFromTurns(double turns) =>
        (turns + 1) / CombatConstants.TurnsPerRound;
}
