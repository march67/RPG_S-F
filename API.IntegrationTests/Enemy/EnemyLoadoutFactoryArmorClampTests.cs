namespace BackBase.API.IntegrationTests.Enemy;

using BackBase.Domain.Constants;
using BackBase.Domain.Enums;
using BackBase.Domain.Services;

/// <summary>
/// AB#824 — armor draws above 100% of the class cap must saturate at the cap. At rank S the upper
/// bound of the armor window is intentionally above 100, so the cap is hit with high probability.
/// </summary>
[Trait("Category", "Integration")]
public sealed class EnemyLoadoutFactoryArmorClampTests
{
    private const int SampleCount = 500;
    private const int Level = 30;

    [Theory]
    [InlineData(CharacterClass.Warrior)]
    [InlineData(CharacterClass.Ranger)]
    [InlineData(CharacterClass.Mage)]
    public void Build_SRank_MaxRoll_ArmorSaturatesAtClassCap(CharacterClass cls)
    {
        // MaxRollRandomSource forces ArmorPctMax → at S that's 110%, which clamps to 100% of class cap.
        var snapshot = EnemyLoadoutFactory.Build(Level, QuestRank.S, cls, new MaxRollRandomSource());
        var classCap = CharacterClassDefinitions.Profiles[cls].ArmorPercent;

        Assert.Equal(classCap, snapshot.ArmorPercent);
    }

    [Theory]
    [InlineData(CharacterClass.Warrior)]
    [InlineData(CharacterClass.Ranger)]
    [InlineData(CharacterClass.Mage)]
    public void Build_SRank_RandomSamples_NeverExceedClassCap(CharacterClass cls)
    {
        var classCap = CharacterClassDefinitions.Profiles[cls].ArmorPercent;
        var hitCapAtLeastOnce = false;

        for (var sample = 0; sample < SampleCount; sample++)
        {
            var rng = new SeededRandomSource(seed: sample);
            var snapshot = EnemyLoadoutFactory.Build(Level, QuestRank.S, cls, rng);

            Assert.True(snapshot.ArmorPercent <= classCap,
                $"sample {sample}: armor {snapshot.ArmorPercent} exceeds class cap {classCap}");
            if (snapshot.ArmorPercent == classCap)
                hitCapAtLeastOnce = true;
        }

        Assert.True(hitCapAtLeastOnce,
            $"Expected at least one S-rank sample to saturate at the class cap ({classCap}%) for {cls}.");
    }

    [Theory]
    [InlineData(CharacterClass.Warrior)]
    [InlineData(CharacterClass.Mage)]
    public void Build_FRank_MaxRoll_ArmorBelowClassCap(CharacterClass cls)
    {
        // F-rank max draw is 30% of the class cap; even MaxRoll cannot saturate.
        var snapshot = EnemyLoadoutFactory.Build(Level, QuestRank.F, cls, new MaxRollRandomSource());
        var classCap = CharacterClassDefinitions.Profiles[cls].ArmorPercent;

        Assert.True(snapshot.ArmorPercent < classCap,
            $"F-rank armor {snapshot.ArmorPercent} should stay strictly below class cap {classCap} for {cls}");
    }
}
