using BackBase.Domain.Common;
using BackBase.Domain.Constants;
using BackBase.Domain.Enums;

namespace BackBase.Domain.ValueObjects;

public sealed record CharacterClassProfile
{
    public string Description { get; }
    public CharacterRole Role { get; }
    public PrimaryAttribute PrimaryAttribute { get; }
    public int BaseStrength { get; }
    public int BaseAgility { get; }
    public int BaseIntelligence { get; }
    public ClassTechnique Technique { get; }
    public int DodgeChancePercent { get; }
    public int ArmorPercent { get; }
    public int ArmorPierceChancePercent { get; }

    public CharacterClassProfile(
        string Description,
        CharacterRole Role,
        PrimaryAttribute PrimaryAttribute,
        int BaseStrength,
        int BaseAgility,
        int BaseIntelligence,
        ClassTechnique Technique,
        int DodgeChancePercent,
        int ArmorPercent,
        int ArmorPierceChancePercent)
    {
        EnsurePercent(DodgeChancePercent);
        EnsurePercent(ArmorPercent);
        EnsurePercent(ArmorPierceChancePercent);

        this.Description = Description;
        this.Role = Role;
        this.PrimaryAttribute = PrimaryAttribute;
        this.BaseStrength = BaseStrength;
        this.BaseAgility = BaseAgility;
        this.BaseIntelligence = BaseIntelligence;
        this.Technique = Technique;
        this.DodgeChancePercent = DodgeChancePercent;
        this.ArmorPercent = ArmorPercent;
        this.ArmorPierceChancePercent = ArmorPierceChancePercent;
    }

    private static void EnsurePercent(int value)
    {
        if (value < 0 || value > GameMath.PercentScale)
            throw new DomainException("Percentage values must be between 0 and 100.");
    }
}
