namespace BackBase.API.IntegrationTests.Enemy;

using BackBase.API.IntegrationTests.Combat;
using BackBase.Domain.Common;
using BackBase.Domain.Constants;
using BackBase.Domain.Enums;
using BackBase.Domain.Services;

public sealed class EnemyLoadoutFactoryTests
{
    // Snapshot.Strength = profile.BaseStrength + (strengthLevel - 1) + itemPrimary.
    // Reversing: (snapshot.Strength - BaseStrength + 1) == scaledStrengthLevel + itemPrimary,
    // which is exactly what we compare to (perfect.StrengthLevel + perfect.ItemPrimary) * fractionMax.
    private static double JitterUpperMultiplier(QuestRank rank) =>
        1.0 + EnemyRankScaling.ByRank[rank].JitterPercent / 100.0;
    private static double JitterLowerMultiplier(QuestRank rank) =>
        1.0 - EnemyRankScaling.ByRank[rank].JitterPercent / 100.0;

    [Fact]
    public void Build_Warrior_RankS_Level50_MaxRoll_MainStatWithinFivePercentOfPerfect()
    {
        var perfect = RepresentativeLoadoutFactory.PerfectInputsFor(CharacterClass.Warrior, 50);
        var perfectStrengthTotal = perfect.StrengthLevel + perfect.ItemPrimary;
        // MaxRollRandomSource returns FractionMax on NextDouble, MAX on every NextInt.
        var sFractionMax = EnemyRankScaling.ByRank[QuestRank.S].FractionMax;

        var snapshot = EnemyLoadoutFactory.Build(50, QuestRank.S, CharacterClass.Warrior, new MaxRollRandomSource());

        var profile = CharacterClassDefinitions.Profiles[CharacterClass.Warrior];
        var snapshotStrengthTotal = snapshot.Strength - profile.BaseStrength + 1;
        var ceiling = perfectStrengthTotal * sFractionMax * JitterUpperMultiplier(QuestRank.S);
        var floor = perfectStrengthTotal * sFractionMax * JitterLowerMultiplier(QuestRank.S);
        Assert.True(snapshotStrengthTotal <= Math.Ceiling(ceiling),
            $"snapshot strength total {snapshotStrengthTotal} exceeds {ceiling}");
        Assert.True(snapshotStrengthTotal >= floor,
            $"snapshot strength total {snapshotStrengthTotal} is below {floor}");
    }

    [Fact]
    public void Build_Warrior_RankF_Level50_MaxRoll_MainStatBelowFractionMax()
    {
        var perfect = RepresentativeLoadoutFactory.PerfectInputsFor(CharacterClass.Warrior, 50);
        var perfectStrengthTotal = perfect.StrengthLevel + perfect.ItemPrimary;
        var fFractionMax = EnemyRankScaling.ByRank[QuestRank.F].FractionMax;

        var snapshot = EnemyLoadoutFactory.Build(50, QuestRank.F, CharacterClass.Warrior, new MaxRollRandomSource());

        var profile = CharacterClassDefinitions.Profiles[CharacterClass.Warrior];
        var snapshotStrengthTotal = snapshot.Strength - profile.BaseStrength + 1;
        var jitterUpper = JitterUpperMultiplier(QuestRank.F);
        var ceiling = Math.Ceiling(perfectStrengthTotal * fFractionMax * jitterUpper);
        Assert.True(snapshotStrengthTotal <= ceiling,
            FormattableString.Invariant(
                $"snapshot strength total {snapshotStrengthTotal} exceeds {fFractionMax * jitterUpper:F3} * perfect = {ceiling}"));
    }

    [Fact]
    public void Build_Warrior_Level10_DeterministicZeroJitter_FractionPointFour_ArmorDraw48_MatchesGoldenSnapshot()
    {
        // Inputs are independent of rank because we drive the rng directly:
        //   - 1 NextDouble for fraction window draw → 0.40
        //   - 9 NextInt zeros for per-input jitter (no-op)
        //   - 1 NextInt for armor percent of class cap → 48 (→ 48 * 50 / 100 = 24 armor%)
        var rng = new DeterministicRandomSource(
            intSequence: new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 48 },
            doubleSequence: new[] { 0.40 });

        var snapshot = EnemyLoadoutFactory.Build(10, QuestRank.C, CharacterClass.Warrior, rng);

        Assert.Equal(CombatantKind.Enemy, snapshot.Kind);
        Assert.Equal(CharacterClass.Warrior, snapshot.Class);
        Assert.Equal(10, snapshot.Level);
        Assert.Equal("Ogre", snapshot.Name);

        // Computed: Warrior lvl 10 perfect → (str=64,agi=46,int=46,itemPrim=80,itemVit=80,critPts=500,
        //                                    critDmg=400,weapon=4..18).
        // Scaled at 0.40 (no jitter): str=26, agi=18, int=18, itemPrim=32, itemVit=32, critPts=200,
        //                             critDmg=160, weaponMin=2, weaponMax=7.
        // Total strength = BaseStrength(14) + (26-1) + 32 = 71.
        Assert.Equal(71, snapshot.Strength);
        // mainStat=71 → HP = (5+10+32)*71*4/12 = 13348/12 = 1112.
        Assert.Equal(1112, snapshot.MaxHp);
        // damage = (71/10) * weapon → min=floor(7.1*2)=14, max=floor(7.1*7)=49.
        Assert.Equal(14, snapshot.DamageRange.Min);
        Assert.Equal(49, snapshot.DamageRange.Max);
        // critChance: (7 + 200)/10 = 20, clamped [0,60].
        Assert.Equal(20, snapshot.CritChancePercent);
        // critDmg: 100 + floor((12*23 + 2.5*160)/10) = 100 + 67 = 167, clamped [100,300].
        Assert.Equal(167, snapshot.CritDamagePercent);
        // armor: armorPctDraw=48, min(48,100)=48, round(48 * 50 / 100) = 24, clamped [0,50].
        Assert.Equal(24, snapshot.ArmorPercent);
    }

    [Fact]
    public void Build_Mage_Level10_DeterministicZeroJitter_FractionPointFour_ArmorDraw40_MatchesGoldenSnapshot()
    {
        // 9 NextInt zeros for jitter, 1 NextInt=40 for armor (→ round(40 * 10 / 100) = 4).
        var rng = new DeterministicRandomSource(
            intSequence: new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 40 },
            doubleSequence: new[] { 0.40 });

        var snapshot = EnemyLoadoutFactory.Build(10, QuestRank.C, CharacterClass.Mage, rng);

        Assert.Equal(CombatantKind.Enemy, snapshot.Kind);
        Assert.Equal(CharacterClass.Mage, snapshot.Class);
        Assert.Equal(10, snapshot.Level);
        Assert.Equal("Ogre", snapshot.Name);
        Assert.Equal(PrimaryAttribute.Intelligence, snapshot.PrimaryAttribute);

        // Frozen actuals captured from a deterministic zero-jitter Build at level 10, fraction 0.40.
        Assert.Equal(71, snapshot.Intelligence);
        Assert.Equal(278, snapshot.MaxHp);
        Assert.Equal(56, snapshot.DamageRange.Min);
        Assert.Equal(319, snapshot.DamageRange.Max);
        Assert.Equal(20, snapshot.CritChancePercent);
        Assert.Equal(168, snapshot.CritDamagePercent);
        Assert.Equal(4, snapshot.ArmorPercent);
    }

    [Fact]
    public void Build_Ranger_Level10_DeterministicZeroJitter_FractionPointFour_ArmorDraw47_MatchesGoldenSnapshot()
    {
        // 9 NextInt zeros for jitter, 1 NextInt=47 for armor (→ round(47 * 30 / 100) = 14).
        var rng = new DeterministicRandomSource(
            intSequence: new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 47 },
            doubleSequence: new[] { 0.40 });

        var snapshot = EnemyLoadoutFactory.Build(10, QuestRank.C, CharacterClass.Ranger, rng);

        Assert.Equal(CombatantKind.Enemy, snapshot.Kind);
        Assert.Equal(CharacterClass.Ranger, snapshot.Class);
        Assert.Equal(10, snapshot.Level);
        Assert.Equal("Ogre", snapshot.Name);
        Assert.Equal(PrimaryAttribute.Agility, snapshot.PrimaryAttribute);

        // Frozen actuals captured from a deterministic zero-jitter Build at level 10, fraction 0.40.
        Assert.Equal(71, snapshot.Agility);
        Assert.Equal(556, snapshot.MaxHp);
        Assert.Equal(21, snapshot.DamageRange.Min);
        Assert.Equal(113, snapshot.DamageRange.Max);
        Assert.Equal(20, snapshot.CritChancePercent);
        Assert.Equal(225, snapshot.CritDamagePercent);
        Assert.Equal(14, snapshot.ArmorPercent);
    }

    [Fact]
    public void Build_UnknownRank_ThrowsUnknownRank()
    {
        var ex = Assert.Throws<DomainException>(
            () => EnemyLoadoutFactory.Build(10, (QuestRank)999, CharacterClass.Warrior, new MaxRollRandomSource()));
        Assert.Equal(EnemyDomainErrors.UnknownRank, ex.Message);
    }

    [Fact]
    public void Build_LevelZero_ThrowsLevelGuard()
    {
        Assert.Throws<DomainException>(
            () => EnemyLoadoutFactory.Build(0, QuestRank.C, CharacterClass.Warrior, new MaxRollRandomSource()));
    }

    [Fact]
    public void Build_NullRng_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(
            () => EnemyLoadoutFactory.Build(10, QuestRank.C, CharacterClass.Warrior, null!));
    }
}
