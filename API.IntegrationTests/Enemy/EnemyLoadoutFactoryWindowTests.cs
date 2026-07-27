namespace BackBase.API.IntegrationTests.Enemy;

using BackBase.Domain.Constants;
using BackBase.Domain.Enums;
using BackBase.Domain.Services;
using BackBase.Domain.ValueObjects;

/// <summary>
/// AB#823 — verifies that the per-rank fraction window drives every enemy stat through a bounded
/// random multiplier inside [FractionMin, FractionMax]. Sample N=1000 enemies with a seeded RNG and
/// assert that the main-stat total stays inside the analytical envelope at all times.
/// </summary>
[Trait("Category", "Integration")]
public sealed class EnemyLoadoutFactoryWindowTests
{
    private const int SampleCount = 1_000;
    private const int Level = 10;

    [Theory]
    [InlineData(QuestRank.F, CharacterClass.Warrior)]
    [InlineData(QuestRank.C, CharacterClass.Mage)]
    [InlineData(QuestRank.S, CharacterClass.Ranger)]
    public void Build_FractionDraws_StayInsideRankWindow(QuestRank rank, CharacterClass cls)
    {
        var scaling = EnemyRankScaling.ByRank[rank];
        var profile = CharacterClassDefinitions.Profiles[cls];
        var perfect = RepresentativeLoadoutFactory.PerfectInputsFor(cls, Level);
        var perfectMainStatTotal = ResolveMainStatLevel(cls, perfect) + perfect.ItemPrimary;
        var baseMainStat = ResolveBaseMainStat(profile);

        var jitterUpper = 1.0 + scaling.JitterPercent / 100.0;
        var jitterLower = 1.0 - scaling.JitterPercent / 100.0;
        // Main stat total = base + (scaledMainLevel - 1) + scaledItemPrimary.
        // Both scaled values are jittered around fraction * perfect, so the overall envelope is
        // [perfectMainStatTotal * fractionMin * jitterLower, perfectMainStatTotal * fractionMax * jitterUpper]
        // with the base offset added on top.
        var lowerBound = baseMainStat - 1 + perfectMainStatTotal * scaling.FractionMin * jitterLower;
        var upperBound = baseMainStat - 1 + perfectMainStatTotal * scaling.FractionMax * jitterUpper;

        for (var sample = 0; sample < SampleCount; sample++)
        {
            var rng = new SeededRandomSource(seed: sample);
            var snapshot = EnemyLoadoutFactory.Build(Level, rank, cls, rng);

            var mainStat = snapshot.AttributeValue(profile.PrimaryAttribute);
            Assert.True(mainStat >= Math.Floor(lowerBound) - 1,
                $"sample {sample}: main stat {mainStat} below floor {lowerBound:F2}");
            Assert.True(mainStat <= Math.Ceiling(upperBound) + 1,
                $"sample {sample}: main stat {mainStat} above ceiling {upperBound:F2}");
        }
    }

    private static int ResolveMainStatLevel(CharacterClass cls, ClassLoadoutInputs inputs) =>
        CharacterClassDefinitions.Profiles[cls].PrimaryAttribute switch
        {
            PrimaryAttribute.Strength => inputs.StrengthLevel,
            PrimaryAttribute.Agility => inputs.AgilityLevel,
            PrimaryAttribute.Intelligence => inputs.IntelligenceLevel,
            _ => throw new InvalidOperationException("Unknown primary attribute"),
        };

    private static int ResolveBaseMainStat(CharacterClassProfile profile) =>
        profile.PrimaryAttribute switch
        {
            PrimaryAttribute.Strength => profile.BaseStrength,
            PrimaryAttribute.Agility => profile.BaseAgility,
            PrimaryAttribute.Intelligence => profile.BaseIntelligence,
            _ => throw new InvalidOperationException("Unknown primary attribute"),
        };
}
