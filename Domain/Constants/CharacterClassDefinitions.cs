using BackBase.Domain.Enums;
using BackBase.Domain.ValueObjects;

namespace BackBase.Domain.Constants;

public static class CharacterClassDefinitions
{
    public const int ArmorBaseFactor = 2;

    public static readonly IReadOnlyDictionary<CharacterClass, int> ClassArmorWeight =
        new Dictionary<CharacterClass, int>
        {
            [CharacterClass.Warrior] = 5,
            [CharacterClass.Ranger] = 3,
            [CharacterClass.Mage] = 1
        };

    public static readonly IReadOnlyDictionary<CharacterClass, CharacterClassProfile> Profiles =
        new Dictionary<CharacterClass, CharacterClassProfile>
        {
            [CharacterClass.Warrior] = new(
                Description: "A frontline tank with the highest HP and up to 50% armor; enrages below half HP for a chance at an extra strike. Prioritizes HP and strength.",
                Role: CharacterRole.Tank,
                PrimaryAttribute: PrimaryAttribute.Strength,
                BaseStrength: 14,
                BaseAgility: 6,
                BaseIntelligence: 4,
                Technique: new ClassTechnique("Rage", "Below 50% HP, 50% chance to strike twice"),
                DodgeChancePercent: 0,
                ArmorPercent: 50,
                ArmorPierceChancePercent: 0),
            [CharacterClass.Ranger] = new(
                Description: "A nimble scout with 30% dodge and 30% armor who lands the deadliest critical hits.",
                Role: CharacterRole.Scout,
                PrimaryAttribute: PrimaryAttribute.Agility,
                BaseStrength: 8,
                BaseAgility: 14,
                BaseIntelligence: 6,
                Technique: new ClassTechnique("Evasion", "Chance to dodge incoming attacks"),
                DodgeChancePercent: 30,
                ArmorPercent: 30,
                ArmorPierceChancePercent: 0),
            [CharacterClass.Mage] = new(
                Description: "A fragile caster with the highest raw damage but lowest HP and only 10% armor; its precise strikes have a 50% chance per attack to ignore both armor and dodge.",
                Role: CharacterRole.Caster,
                PrimaryAttribute: PrimaryAttribute.Intelligence,
                BaseStrength: 5,
                BaseAgility: 7,
                BaseIntelligence: 14,
                Technique: new ClassTechnique("Precise Strike", "50% chance per attack to ignore both armor and dodge"),
                DodgeChancePercent: 0,
                ArmorPercent: 10,
                ArmorPierceChancePercent: 50)
        };
}
