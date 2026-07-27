using BackBase.Domain.Common;
using BackBase.Domain.Constants;

namespace BackBase.Domain.ValueObjects;

public sealed record RankScaling
{
    public double FractionMin { get; }
    public double FractionMax { get; }
    public int ArmorPctMin { get; }
    public int ArmorPctMax { get; }
    public double JitterPercent { get; }

    public RankScaling(
        double fractionMin,
        double fractionMax,
        int armorPctMin,
        int armorPctMax,
        double jitterPercent)
    {
        if (!double.IsFinite(fractionMin) || !double.IsFinite(fractionMax))
            throw new DomainException(EnemyDomainErrors.RankScalingFractionNotFinite);
        if (fractionMax < fractionMin)
            throw new DomainException(EnemyDomainErrors.RankScalingFractionOrder);
        if (armorPctMin < 0)
            throw new DomainException(EnemyDomainErrors.RankScalingArmorNegative);
        if (armorPctMax < armorPctMin)
            throw new DomainException(EnemyDomainErrors.RankScalingArmorOrder);
        if (!double.IsFinite(jitterPercent) || jitterPercent < 0)
            throw new DomainException(EnemyDomainErrors.RankScalingJitterInvalid);

        FractionMin = fractionMin;
        FractionMax = fractionMax;
        ArmorPctMin = armorPctMin;
        ArmorPctMax = armorPctMax;
        JitterPercent = jitterPercent;
    }
}
