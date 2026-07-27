namespace BackBase.API.IntegrationTests.Fixtures;

using BackBase.Domain.Interfaces;

// A fully deterministic IRandomSource tailored to drive the quest-completion loot path.
//
// The quest handler resolves combat and (on victory) the loot drop through the SAME IRandomSource,
// and combat consumes a variable, unknowable number of draws first. A queue-based source therefore
// cannot reliably reach the loot draws. Instead this source returns CONSTANT values chosen so the
// combat outcome is unaffected while the loot result is pinned:
//
//   * NextPercent() -> a fixed percent. For a Warrior attacker vs a Warrior enemy, the class profile
//     has DodgeChancePercent = 0 and ArmorPierceChancePercent = 0, so the only combat effect of this
//     value is whether a strike crits (cosmetic; the overwhelming stat gap wins regardless). The same
//     value drives LootGenerator.RollDropGate: < DropChancePercent (25) drops, >= 25 does not.
//
//   * NextInt(min, max) -> a fixed "target" expressed as a percent of the [min, max] span, then
//     clamped into range. This keeps every range-bounded draw valid (combat damage roll, item-stat
//     shuffle, armor/weapon rolls, PickRandomSlot index, and the rarity roll over [0, 99]). A high
//     target maxes the rarity band (Legendary on high ranks) and maxes the damage roll (one-shot);
//     a low target pins the lowest rarity band.
//
// Use the named factory methods so each test reads as the scenario it encodes.
public sealed class ScriptedLootRandomSource : IRandomSource
{
    private const int DropGatePercent = 0;
    private const int NoDropGatePercent = 99;
    private const int HighBandTargetPercent = 99;
    private const int LowBandTargetPercent = 0;

    private readonly int _percent;
    private readonly int _intTargetPercent;

    private ScriptedLootRandomSource(int percent, int intTargetPercent)
    {
        _percent = percent;
        _intTargetPercent = intTargetPercent;
    }

    // Forces the 25% drop gate to PASS and pins the rarity roll to the top band
    // (Legendary on ranks that carry it; Common on rank F where Common == 100%).
    public static ScriptedLootRandomSource ForceDropHighRarity() =>
        new(DropGatePercent, HighBandTargetPercent);

    // Forces the drop gate to PASS and pins the rarity roll to the bottom band (always Common).
    public static ScriptedLootRandomSource ForceDropLowRarity() =>
        new(DropGatePercent, LowBandTargetPercent);

    // Forces the 25% drop gate to FAIL (no item generated, no draws past the gate consumed).
    public static ScriptedLootRandomSource ForceNoDrop() =>
        new(NoDropGatePercent, LowBandTargetPercent);

    public int NextInt(int minInclusive, int maxInclusive)
    {
        var span = maxInclusive - minInclusive;
        var offset = span * _intTargetPercent / 100;
        return minInclusive + Math.Clamp(offset, 0, span);
    }

    public int NextPercent() => _percent;

    public bool NextBool() => true;

    public double NextDouble(double minInclusive, double maxInclusive) => maxInclusive;
}
