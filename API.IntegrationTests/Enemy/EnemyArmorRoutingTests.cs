namespace BackBase.API.IntegrationTests.Enemy;

using BackBase.Domain.Constants;
using BackBase.Domain.Entities;
using BackBase.Domain.Enums;
using BackBase.Domain.ValueObjects;

/// <summary>
/// AB#796 — enemies no longer enjoy a free class-cap armor floor. An enemy with Armor = 0 must
/// produce a snapshot with ArmorPercent = 0. Enemies with Armor at the class cap must produce a
/// snapshot pinned to that cap.
/// </summary>
[Trait("Category", "Integration")]
public sealed class EnemyArmorRoutingTests
{
    [Theory]
    [InlineData(CharacterClass.Warrior)]
    [InlineData(CharacterClass.Ranger)]
    [InlineData(CharacterClass.Mage)]
    public void Snapshot_EnemyArmorZero_ProducesZeroArmorPercent(CharacterClass cls)
    {
        var enemy = Enemy.Create(
            "Naked Foe",
            description: null,
            cls,
            level: 20,
            strengthLevel: 5,
            agilityLevel: 5,
            intelligenceLevel: 5,
            critChanceLevel: 1,
            armor: 0);

        var snapshot = CombatantSnapshot.FromEnemy(enemy);

        Assert.Equal(0, snapshot.ArmorPercent);
    }

    [Theory]
    [InlineData(CharacterClass.Warrior)]
    [InlineData(CharacterClass.Ranger)]
    [InlineData(CharacterClass.Mage)]
    public void Snapshot_EnemyArmorAtClassCap_ProducesClassCapArmorPercent(CharacterClass cls)
    {
        var classCap = CharacterClassDefinitions.Profiles[cls].ArmorPercent;
        var enemy = Enemy.Create(
            "Capped Foe",
            description: null,
            cls,
            level: 20,
            strengthLevel: 5,
            agilityLevel: 5,
            intelligenceLevel: 5,
            critChanceLevel: 1,
            armor: classCap);

        var snapshot = CombatantSnapshot.FromEnemy(enemy);

        Assert.Equal(classCap, snapshot.ArmorPercent);
    }

    [Theory]
    [InlineData(CharacterClass.Warrior, 80)]
    [InlineData(CharacterClass.Ranger, 80)]
    [InlineData(CharacterClass.Mage, 80)]
    public void Snapshot_EnemyArmorAboveClassCap_ClampsToClassCap(CharacterClass cls, int armorAboveCap)
    {
        // Defensive re-clamp: even if a row drifted past the cap, the snapshot must respect it.
        var classCap = CharacterClassDefinitions.Profiles[cls].ArmorPercent;
        var enemy = Enemy.Create(
            "Drifted Foe",
            description: null,
            cls,
            level: 20,
            strengthLevel: 5,
            agilityLevel: 5,
            intelligenceLevel: 5,
            critChanceLevel: 1,
            armor: armorAboveCap);

        var snapshot = CombatantSnapshot.FromEnemy(enemy);

        Assert.Equal(classCap, snapshot.ArmorPercent);
    }
}
