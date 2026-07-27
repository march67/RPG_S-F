using BackBase.Domain.Enums;
using BackBase.Domain.ValueObjects;

namespace BackBase.Domain.Constants;

/// <summary>
/// Per-quest-rank scaling applied to the "perfect" class loadout (legendary items + max bought levels)
/// when generating enemies via <see cref="Services.EnemyLoadoutFactory"/>.
/// Each rank carries a random FRACTION WINDOW (FractionMin..FractionMax) of which one draw is shared
/// across every non-armor input (attribute levels, item primary/vitality/crit/critdmg, weapon range),
/// plus an independent ARMOR WINDOW expressed as a PERCENTAGE OF THE CLASS CAP (Warrior 50%, Ranger 30%,
/// Mage 10%) with values above 100% saturating at the cap. JitterPercent is applied per non-armor input.
/// Philosophy: a generated enemy is a fraction of the perfect-stuff player. F is near-naked; S can
/// approach but not exceed the cap. Windows intentionally overlap between adjacent ranks so the curve
/// is smooth on average while preserving the strict ladder F &lt; E &lt; ... &lt; S in expectation.
/// Anchors validated through /api/admin/combat-balance?ranks=... 1v1 against a max-roll player (AB#798).
/// </summary>
public static class EnemyRankScaling
{
    public static readonly IReadOnlyDictionary<QuestRank, RankScaling> ByRank = new Dictionary<QuestRank, RankScaling>
    {
        // F is tuned slightly below the user-validated 0.30 ceiling to preserve the "naked L1
        // player clears F" invariant guarded by NakedMage/NakedRangerBaselineTests (AB#802).
        [QuestRank.F] = new(0.00, 0.15, 0, 15, 5.0),
        [QuestRank.E] = new(0.02, 0.32, 5, 40, 5.0),
        [QuestRank.D] = new(0.03, 0.33, 15, 55, 5.0),
        [QuestRank.C] = new(0.05, 0.35, 30, 70, 5.0),
        [QuestRank.B] = new(0.15, 0.45, 70, 100, 5.0),
        [QuestRank.A] = new(0.25, 0.50, 85, 105, 5.0),
        [QuestRank.S] = new(0.45, 0.55, 95, 110, 5.0),
    };
}
