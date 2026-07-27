// ===========================================================================
// Determinism contract for CombatEngine.ResolveStrike (per-strike RNG order):
//
//   1. NextPercent()  -> dodge roll (compared to defender.DodgeChancePercent).
//      If dodge wins, NO further draws happen for this strike. Turn emitted is
//      Action=Dodged, Damage=0, IsCritical=false, DefenderHpAfter unchanged.
//   2. NextInt(min, max) -> base damage roll (only if dodge failed).
//   3. NextPercent() -> crit roll (compared to attacker.CritChancePercent).
//
// After the strike, the engine may ALSO consume an extra NextPercent() for
// the Warrior Rage roll, ONLY if ALL of the following hold:
//   - Attacker class == Warrior
//   - Attacker's HP at the start of the iteration < MaxHp * 50 / 100
//   - lastTurn.Action == Attack (NOT Dodged, NOT RageStrike)
//   - rageTurnNumber (= currentTurnNumber + 1) <= MaxTurns
// If all hold, NextPercent() is drawn; if it's < 50 the rage strike resolves
// (consuming its own dodge + damage + crit triple). A rage strike NEVER chains
// another rage roll.
//
// All DeterministicRandomSource sequences below are budgeted exactly. Any
// deviation from this contract will exhaust a sequence and throw.
// ===========================================================================

namespace BackBase.API.IntegrationTests.Combat;

using BackBase.Domain.Enums;
using BackBase.Domain.Services;
using BackBase.Domain.ValueObjects;

public sealed class CombatEngineClassMechanicsTests
{
    private const int CombatMaxTurns = BackBase.Domain.Constants.CombatConstants.MaxTurns;
    private const int CombatMinDamagePerStrike = 1;

    private static CombatantSnapshot MakeSnapshot(
        CombatantKind kind = CombatantKind.Character,
        int strength = 5,
        int agility = 5,
        int intelligence = 5,
        int level = 1,
        int maxHp = 100,
        int damageMin = 5,
        int damageMax = 5,
        int critChance = 0,
        int critDamage = 100,
        CharacterClass characterClass = CharacterClass.Warrior,
        int dodgeChancePercent = 0,
        PrimaryAttribute primaryAttribute = PrimaryAttribute.Strength,
        int armorPercent = 0,
        int armorPierceChancePercent = 0,
        string name = "Combatant")
        => new(
            Guid.NewGuid(),
            kind,
            name,
            level,
            strength,
            agility,
            intelligence,
            maxHp,
            new DamageRange(damageMin, damageMax),
            critChance,
            critDamage,
            characterClass,
            dodgeChancePercent,
            primaryAttribute,
            armorPercent,
            armorPierceChancePercent);

    [Fact]
    public void Resolve_RangerDefender_DodgesAttack_EmitsDodgedTurn_NoDamage()
    {
        // Ranger defender (Dodge=25). Dodge percent draw returns 0 < 25 => dodge wins.
        // Attacker dies on Turn 2 from defender's counter so we keep the fight short.
        var attacker = MakeSnapshot(
            agility: 10, maxHp: 10, damageMin: 10, damageMax: 10,
            characterClass: CharacterClass.Warrior, name: "Attacker");
        var defender = MakeSnapshot(
            agility: 5, maxHp: 100, damageMin: 100, damageMax: 100,
            characterClass: CharacterClass.Ranger, dodgeChancePercent: 25, name: "Defender");

        // Initiative is now a pure coin flip: boolSequence[true] makes the attacker strike first,
        // preserving this test's A->D-then-D->A ordering.
        // T1: A->D dodge(0 => dodge wins). No int/crit drawn.
        // T2: D->A dodge(99 => fails), int(100), crit(99). A dies.
        var rng = new DeterministicRandomSource(
            intSequence: new[] { 100 },
            percentSequence: new[] { 0, 99, 99 },
            boolSequence: new[] { true });

        var result = CombatEngine.Resolve(attacker, defender, rng);

        Assert.True(result.Turns.Count >= 1);
        var dodgedTurn = result.Turns[0];
        Assert.Equal(attacker.Id, dodgedTurn.AttackerId);
        Assert.Equal(defender.Id, dodgedTurn.DefenderId);
        Assert.Equal(CombatAction.Dodged, dodgedTurn.Action);
        Assert.Equal(0, dodgedTurn.Damage);
        Assert.False(dodgedTurn.IsCritical);
        Assert.Equal(defender.MaxHp, dodgedTurn.DefenderHpAfter);
    }

    [Fact]
    public void Resolve_RangerDefender_DodgeFails_NormalAttackResolves()
    {
        // Ranger defender (Dodge=25). Dodge percent draw returns 99 >= 25 => no dodge.
        // Defender strength = 0 so the attacker's STR-vs-STR mitigation is a no-op
        // (str / (str + 0) = 1): the rolled 10 lands in full.
        var attacker = MakeSnapshot(
            strength: 10, agility: 10, maxHp: 10, damageMin: 10, damageMax: 10,
            characterClass: CharacterClass.Warrior, primaryAttribute: PrimaryAttribute.Strength,
            name: "Attacker");
        var defender = MakeSnapshot(
            strength: 0, agility: 5, maxHp: 100, damageMin: 100, damageMax: 100,
            characterClass: CharacterClass.Ranger, dodgeChancePercent: 25,
            primaryAttribute: PrimaryAttribute.Agility, name: "Defender");

        // boolSequence[true] -> attacker strikes first (A->D), as before.
        // T1: A->D dodge(99 => fails), int(10), crit(99). D 100->90.
        // T2: D->A dodge(99), int(100), crit(99). A dies.
        var rng = new DeterministicRandomSource(
            intSequence: new[] { 10, 100 },
            percentSequence: new[] { 99, 99, 99, 99 },
            boolSequence: new[] { true });

        var result = CombatEngine.Resolve(attacker, defender, rng);

        Assert.True(result.Turns.Count >= 1);
        var firstTurn = result.Turns[0];
        Assert.Equal(attacker.Id, firstTurn.AttackerId);
        Assert.Equal(defender.Id, firstTurn.DefenderId);
        Assert.Equal(CombatAction.Attack, firstTurn.Action);
        Assert.False(firstTurn.IsCritical);
        Assert.Equal(10, firstTurn.Damage);
        Assert.Equal(90, firstTurn.DefenderHpAfter);
    }

    [Fact]
    public void Resolve_DefenderSameStatEqualsAttacker_HalvesDamage()
    {
        // Stat-vs-stat mitigation: damage * attackerMainStat / (attackerMainStat + defenderSameStat).
        // Attacker STR=50, defender STR=50 -> 100 * 50 / (50 + 50) = 50 (×0.5).
        var attacker = MakeSnapshot(
            strength: 50, agility: 10, maxHp: 100, damageMin: 100, damageMax: 100,
            characterClass: CharacterClass.Warrior, primaryAttribute: PrimaryAttribute.Strength,
            name: "Attacker");
        var defender = MakeSnapshot(
            strength: 50, agility: 5, maxHp: 50, damageMin: 1, damageMax: 1,
            characterClass: CharacterClass.Warrior, primaryAttribute: PrimaryAttribute.Strength,
            name: "Defender");
        // boolSequence[true] -> attacker (higher agi) strikes first, as before.
        var rng = new DeterministicRandomSource(
            intSequence: new[] { 100 },
            percentSequence: new[] { 99, 99 },
            boolSequence: new[] { true });

        var result = CombatEngine.Resolve(attacker, defender, rng);

        Assert.Equal(CombatAction.Attack, result.Turns[0].Action);
        Assert.False(result.Turns[0].IsCritical);
        Assert.Equal(50, result.Turns[0].Damage);
        Assert.Equal(0, result.Turns[0].DefenderHpAfter);
        Assert.Equal(CombatOutcome.AttackerWins, result.Outcome);
    }

    [Fact]
    public void Resolve_DefenderSameStatDoubleAttacker_ReducesDamageToOneThird()
    {
        // Attacker STR=50, defender STR=100 -> 99 * 50 / (50 + 100) = 33 (×0.333, integer floor).
        var attacker = MakeSnapshot(
            strength: 50, agility: 10, maxHp: 100, damageMin: 99, damageMax: 99,
            characterClass: CharacterClass.Warrior, primaryAttribute: PrimaryAttribute.Strength,
            name: "Attacker");
        var defender = MakeSnapshot(
            strength: 100, agility: 5, maxHp: 200, damageMin: 1, damageMax: 1,
            characterClass: CharacterClass.Warrior, primaryAttribute: PrimaryAttribute.Strength,
            name: "Defender");
        // Only turn[0] damage is asserted; the fight continues, so the RNG budget is generous.
        // boolSequence[true] -> attacker (higher agi) strikes first, as before.
        var rng = new DeterministicRandomSource(
            intSequence: Enumerable.Repeat(99, CombatMaxTurns).ToArray(),
            percentSequence: Enumerable.Repeat(99, CombatMaxTurns * 3).ToArray(),
            boolSequence: new[] { true });

        var result = CombatEngine.Resolve(attacker, defender, rng);

        Assert.Equal(CombatAction.Attack, result.Turns[0].Action);
        Assert.Equal(33, result.Turns[0].Damage);
    }

    [Fact]
    public void Resolve_DefenderSameStatTripleAttacker_ReducesDamageToOneQuarter()
    {
        // Attacker STR=50, defender STR=150 -> 100 * 50 / (50 + 150) = 25 (×0.25).
        var attacker = MakeSnapshot(
            strength: 50, agility: 10, maxHp: 100, damageMin: 100, damageMax: 100,
            characterClass: CharacterClass.Warrior, primaryAttribute: PrimaryAttribute.Strength,
            name: "Attacker");
        var defender = MakeSnapshot(
            strength: 150, agility: 5, maxHp: 200, damageMin: 1, damageMax: 1,
            characterClass: CharacterClass.Warrior, primaryAttribute: PrimaryAttribute.Strength,
            name: "Defender");
        // Only turn[0] damage is asserted; the fight continues, so the RNG budget is generous.
        // boolSequence[true] -> attacker (higher agi) strikes first, as before.
        var rng = new DeterministicRandomSource(
            intSequence: Enumerable.Repeat(100, CombatMaxTurns).ToArray(),
            percentSequence: Enumerable.Repeat(99, CombatMaxTurns * 3).ToArray(),
            boolSequence: new[] { true });

        var result = CombatEngine.Resolve(attacker, defender, rng);

        Assert.Equal(CombatAction.Attack, result.Turns[0].Action);
        Assert.Equal(25, result.Turns[0].Damage);
    }

    [Fact]
    public void Resolve_MitigationUsesAttackerPrimaryAttributeOnBothSides()
    {
        // The defender's MATCHING attribute is what mitigates: a Mage attacker (primary INT)
        // is reduced by the defender's INTELLIGENCE, regardless of the defender's own primary.
        // Attacker INT=40, defender INT=40 -> 100 * 40 / (40 + 40) = 50. We force the Mage's
        // armor-pierce (pierce percent = 0 < 50) so the defender's flat armor is bypassed and ONLY
        // the stat contest is exercised; the pierced strike still resolves the stat contest to 50.
        var attacker = MakeSnapshot(
            strength: 5, agility: 10, intelligence: 40, maxHp: 100,
            damageMin: 100, damageMax: 100, characterClass: CharacterClass.Mage,
            primaryAttribute: PrimaryAttribute.Intelligence, armorPierceChancePercent: 50,
            name: "Mage");
        var defender = MakeSnapshot(
            strength: 200, agility: 5, intelligence: 40, maxHp: 50,
            damageMin: 1, damageMax: 1, characterClass: CharacterClass.Warrior,
            primaryAttribute: PrimaryAttribute.Strength, armorPercent: 50, name: "Warrior");
        // boolSequence[true] -> Mage strikes first. Percent order for a Mage: pierce(0 -> pierces,
        // skips dodge + armor), then crit(99 -> no crit).
        var rng = new DeterministicRandomSource(
            intSequence: new[] { 100 },
            percentSequence: new[] { 0, 99 },
            boolSequence: new[] { true });

        var result = CombatEngine.Resolve(attacker, defender, rng);

        Assert.Equal(CombatAction.Attack, result.Turns[0].Action);
        Assert.Equal(50, result.Turns[0].Damage);
        Assert.Equal(0, result.Turns[0].DefenderHpAfter);
    }

    [Fact]
    public void Resolve_MitigationReducesBelowOne_DamageClampedAtMinimum()
    {
        // Tiny attacker stat against a huge defender stat: 1 * 1 / (1 + 1000) = 0 -> clamped to 1.
        var attacker = MakeSnapshot(
            strength: 1, agility: 10, maxHp: 100, damageMin: 1, damageMax: 1,
            characterClass: CharacterClass.Warrior, primaryAttribute: PrimaryAttribute.Strength,
            name: "Attacker");
        var defender = MakeSnapshot(
            strength: 1000, agility: 5, maxHp: 1, damageMin: 1, damageMax: 1,
            characterClass: CharacterClass.Warrior, primaryAttribute: PrimaryAttribute.Strength,
            name: "Defender");
        // boolSequence[true] -> attacker (higher agi) strikes first, as before.
        var rng = new DeterministicRandomSource(
            intSequence: new[] { 1 },
            percentSequence: new[] { 99, 99 },
            boolSequence: new[] { true });

        var result = CombatEngine.Resolve(attacker, defender, rng);

        Assert.Equal(CombatAction.Attack, result.Turns[0].Action);
        Assert.Equal(CombatMinDamagePerStrike, result.Turns[0].Damage);
        Assert.Equal(0, result.Turns[0].DefenderHpAfter);
        Assert.Equal(CombatOutcome.AttackerWins, result.Outcome);
    }

    [Fact]
    public void Resolve_WarriorAttacker_BelowHalfHp_RageProcs_AppendsRageStrike()
    {
        // Setup: Defender hits first (higher agi), brings Warrior attacker from 100 to 40 HP.
        // Then on Warrior's attack, rage roll (0) procs -> a second strike (RageStrike) is emitted.
        // We size defender MaxHp=20 so the rage strike is the killing blow, terminating combat.
        // Both Warriors have equal Strength (default 5), so every strike is halved by the
        // STR-vs-STR mitigation (d * 5 / (5 + 5) = d / 2). Rolling 2x the intended landed
        // damage keeps the HP arithmetic and assertions below unchanged: 120->60, 20->10.
        var attacker = MakeSnapshot(
            agility: 5, maxHp: 100, damageMin: 10, damageMax: 10,
            characterClass: CharacterClass.Warrior, name: "Attacker");
        var defender = MakeSnapshot(
            agility: 10, maxHp: 20, damageMin: 60, damageMax: 60,
            characterClass: CharacterClass.Warrior, name: "Defender");

        // T1 (round 1, x1.0): D->A dodge(99), int(120 -> 60 landed), crit(99). A 100->40.
        // T2 (round 1, x1.0): A->D dodge(99), int(20 -> 10 landed), crit(99). D 20->10. Then rage(0) procs.
        //   RageStrike (turn 3, round 2, x1.25): dodge(99), int(20 -> 10 mitigated -> floor(10*1.25)=12),
        //   crit(99). D 10->0 (clamped). KO.
        // boolSequence[false] -> defender (higher agi) strikes first (D->A), as before.
        var rng = new DeterministicRandomSource(
            intSequence: new[] { 120, 20, 20 },
            percentSequence: new[] { 99, 99, 99, 99, 0, 99, 99 },
            boolSequence: new[] { false });

        var result = CombatEngine.Resolve(attacker, defender, rng);

        Assert.Equal(CombatOutcome.AttackerWins, result.Outcome);
        Assert.Equal(3, result.Turns.Count);

        Assert.Equal(defender.Id, result.Turns[0].AttackerId);
        Assert.Equal(CombatAction.Attack, result.Turns[0].Action);
        Assert.Equal(40, result.Turns[0].DefenderHpAfter);

        Assert.Equal(attacker.Id, result.Turns[1].AttackerId);
        Assert.Equal(CombatAction.Attack, result.Turns[1].Action);
        Assert.Equal(10, result.Turns[1].Damage);
        Assert.Equal(10, result.Turns[1].DefenderHpAfter);

        Assert.Equal(attacker.Id, result.Turns[2].AttackerId);
        Assert.Equal(defender.Id, result.Turns[2].DefenderId);
        Assert.Equal(CombatAction.RageStrike, result.Turns[2].Action);
        Assert.Equal(12, result.Turns[2].Damage);
        Assert.False(result.Turns[2].IsCritical);
        Assert.Equal(0, result.Turns[2].DefenderHpAfter);
    }

    [Fact]
    public void Resolve_WarriorAttacker_BelowHalfHp_RageFailsRoll_NoBonusStrike()
    {
        // Same setup as the rage-procs test, but rage roll returns 99 -> no rage strike.
        // Defender then kills attacker on T3 to terminate combat.
        // Equal Strength -> each strike halved; roll 2x landed damage to preserve the trace.
        var attacker = MakeSnapshot(
            agility: 5, maxHp: 100, damageMin: 10, damageMax: 10,
            characterClass: CharacterClass.Warrior, name: "Attacker");
        var defender = MakeSnapshot(
            agility: 10, maxHp: 1000, damageMin: 60, damageMax: 60,
            characterClass: CharacterClass.Warrior, name: "Defender");

        // T1: D->A dodge(99), int(120 -> 60), crit(99). A 100->40.
        // T2: A->D dodge(99), int(20 -> 10), crit(99). Rage roll(99) -> no rage.
        // T3: D->A dodge(99), int(120 -> 60), crit(99). A 40->0 (would be -20). A dies.
        // boolSequence[false] -> defender (higher agi) strikes first (D->A), as before.
        var rng = new DeterministicRandomSource(
            intSequence: new[] { 120, 20, 120 },
            percentSequence: new[] { 99, 99, 99, 99, 99, 99, 99 },
            boolSequence: new[] { false });

        var result = CombatEngine.Resolve(attacker, defender, rng);

        Assert.Equal(CombatOutcome.DefenderWins, result.Outcome);
        Assert.Equal(3, result.Turns.Count);
        Assert.DoesNotContain(result.Turns, t => t.Action == CombatAction.RageStrike);
        // Turn 2 was the warrior's attack (no rage appended).
        Assert.Equal(attacker.Id, result.Turns[1].AttackerId);
        Assert.Equal(CombatAction.Attack, result.Turns[1].Action);
    }

    [Fact]
    public void Resolve_WarriorAttacker_AboveHalfHp_NoRageRoll()
    {
        // Warrior attacker at full HP kills the defender in a single hit -> no rage check fires.
        // The RNG sequence is sized exactly for ONE strike (no rage percent). Any over-draw throws.
        var attacker = MakeSnapshot(
            agility: 10, maxHp: 100, damageMin: 10, damageMax: 10,
            characterClass: CharacterClass.Warrior, name: "Attacker");
        var defender = MakeSnapshot(
            agility: 5, maxHp: 5, damageMin: 1, damageMax: 1,
            characterClass: CharacterClass.Warrior, name: "Defender");

        // boolSequence[true] -> attacker (higher agi) strikes first (A->D), as before.
        // T1: A->D dodge(99), int(10), crit(99). D dies. NO rage percent drawn.
        var rng = new DeterministicRandomSource(
            intSequence: new[] { 10 },
            percentSequence: new[] { 99, 99 },
            boolSequence: new[] { true });

        var result = CombatEngine.Resolve(attacker, defender, rng);

        Assert.Equal(CombatOutcome.AttackerWins, result.Outcome);
        Assert.Single(result.Turns);
        Assert.Equal(CombatAction.Attack, result.Turns[0].Action);
        Assert.DoesNotContain(result.Turns, t => t.Action == CombatAction.RageStrike);
    }

    [Fact]
    public void Resolve_WarriorAttacker_BelowHalfHp_AttackDodged_NoRageRoll()
    {
        // Warrior attacker is below 50% HP, but the defender is a Ranger and dodges his attack.
        // Since lastTurn.Action == Dodged, rage roll MUST NOT be consumed.
        // Ranger defender (primary Agility) with AGI=10 vs Warrior attacker with AGI=0:
        // the Ranger's AGI-vs-AGI strike lands in full (60 * 10 / (10 + 0) = 60), bringing
        // the Warrior below 50% in one hit. The Warrior's own attack is then dodged.
        var attacker = MakeSnapshot(
            agility: 0, maxHp: 100, damageMin: 10, damageMax: 10,
            characterClass: CharacterClass.Warrior, primaryAttribute: PrimaryAttribute.Strength,
            name: "Attacker");
        var defender = MakeSnapshot(
            agility: 10, maxHp: 1000, damageMin: 60, damageMax: 60,
            characterClass: CharacterClass.Ranger, dodgeChancePercent: 25,
            primaryAttribute: PrimaryAttribute.Agility, name: "Defender");

        // T1: D->A (A's dodge=0). dodge(99 vs 0 -> no dodge), int(60), crit(99). A 100->40.
        // T2: A->D (D's dodge=25). dodge(0 -> dodge wins). No int/crit drawn. NO rage percent.
        // T3: D->A. dodge(99), int(60), crit(99). A 40->0. A dies.
        // boolSequence[false] -> defender (Ranger, higher agi) strikes first (D->A), as before.
        var rng = new DeterministicRandomSource(
            intSequence: new[] { 60, 60 },
            percentSequence: new[] { 99, 99, 0, 99, 99 },
            boolSequence: new[] { false });

        var result = CombatEngine.Resolve(attacker, defender, rng);

        Assert.Equal(CombatOutcome.DefenderWins, result.Outcome);
        Assert.Equal(3, result.Turns.Count);
        Assert.Equal(CombatAction.Dodged, result.Turns[1].Action);
        Assert.Equal(attacker.Id, result.Turns[1].AttackerId);
        Assert.DoesNotContain(result.Turns, t => t.Action == CombatAction.RageStrike);
    }

    [Fact]
    public void Resolve_WarriorRageStrike_CannotItselfTriggerAnotherRage()
    {
        // After a rage strike resolves, the engine MUST NOT roll for ANOTHER rage strike.
        // We verify this with a tight RNG budget: any extra percent draw exhausts the queue.
        var attacker = MakeSnapshot(
            agility: 5, maxHp: 100, damageMin: 10, damageMax: 10,
            characterClass: CharacterClass.Warrior, name: "Attacker");
        var defender = MakeSnapshot(
            agility: 10, maxHp: 2000, damageMin: 60, damageMax: 60,
            characterClass: CharacterClass.Warrior, name: "Defender");

        // Equal Strength -> each strike halved; roll 2x landed damage to preserve the trace.
        // T1: D->A dodge(99), int(120 -> 60), crit(99). A 100->40.
        // T2: A->D dodge(99), int(20 -> 10), crit(99). D 2000->1990. Rage(0) procs.
        // T3 (rage): A->D dodge(99), int(20 -> 10), crit(99). D 1990->1980. NO chained rage check.
        // T4: D->A dodge(99), int(120 -> 60), crit(99). A 40->0. A dies.
        // boolSequence[false] -> defender (higher agi) strikes first (D->A), as before.
        var rng = new DeterministicRandomSource(
            intSequence: new[] { 120, 20, 20, 120 },
            percentSequence: new[] { 99, 99, 99, 99, 0, 99, 99, 99, 99 },
            boolSequence: new[] { false });

        var result = CombatEngine.Resolve(attacker, defender, rng);

        Assert.Equal(CombatOutcome.DefenderWins, result.Outcome);
        Assert.Equal(4, result.Turns.Count);
        Assert.Equal(CombatAction.RageStrike, result.Turns[2].Action);
        // Turn 4 is the defender's strike, NOT another rage from attacker.
        Assert.Equal(defender.Id, result.Turns[3].AttackerId);
        Assert.Equal(CombatAction.Attack, result.Turns[3].Action);
        // Exactly ONE rage strike in this combat.
        Assert.Single(result.Turns, t => t.Action == CombatAction.RageStrike);
    }

    [Fact]
    public void Resolve_WarriorRage_KillingBlowSkipsRageStrike()
    {
        // Warrior attacker below 50% kills defender with his attack. No rage roll/strike appended.
        var attacker = MakeSnapshot(
            agility: 5, maxHp: 100, damageMin: 1000, damageMax: 1000,
            characterClass: CharacterClass.Warrior, name: "Attacker");
        var defender = MakeSnapshot(
            agility: 10, maxHp: 10, damageMin: 60, damageMax: 60,
            characterClass: CharacterClass.Warrior, name: "Defender");

        // Equal Strength -> each strike halved; roll 2x landed damage to preserve the trace.
        // T1: D->A dodge(99), int(120 -> 60), crit(99). A 100->40.
        // T2: A->D dodge(99), int(2000 -> 1000), crit(99). D 10->0. Return immediately. NO rage percent.
        // boolSequence[false] -> defender (higher agi) strikes first (D->A), as before.
        var rng = new DeterministicRandomSource(
            intSequence: new[] { 120, 2000 },
            percentSequence: new[] { 99, 99, 99, 99 },
            boolSequence: new[] { false });

        var result = CombatEngine.Resolve(attacker, defender, rng);

        Assert.Equal(CombatOutcome.AttackerWins, result.Outcome);
        Assert.Equal(2, result.Turns.Count);
        Assert.DoesNotContain(result.Turns, t => t.Action == CombatAction.RageStrike);
        Assert.Equal(attacker.Id, result.Turns[1].AttackerId);
        Assert.Equal(0, result.Turns[1].DefenderHpAfter);
    }

    [Fact]
    public void Resolve_WarriorRage_RespectsMaxTurns_DoesNotExceedCap()
    {
        // Engineered scenario (MaxTurns = 60):
        //   A: Warrior MaxHp=200 (threshold=100) dmg=1 agi=10 -> initiator. Never falls below 100.
        //   D: Warrior MaxHp=150 (threshold=75)  dmg=1 agi=5.
        // Both deal 1 damage. STR-vs-STR mitigation floors each strike to floor(1*5/10)=0, so the
        // round escalation (int(0 * factor)=0) has nothing to scale and every strike clamps to 1.
        // Initiator A strikes on odd iters, opponent D strikes on even iters. Over 60 iters A lands
        // 30 strikes (D HP 150 -> 120, never below 75) and D lands 30 strikes (A HP 200 -> 170, never
        // below 100). Neither combatant ever drops below its rage threshold, so NO rage rolls fire.
        //
        // RNG budget:
        //   ints:    60 strikes * 1 = 60 (all = 1).
        //   percent: 60 strikes * 2 (dodge + crit) + 0 rage rolls = 120. All = 99.
        const int strikes = CombatMaxTurns;
        const int rageChecks = 0; // neither side falls below its threshold within 60 turns

        var attacker = MakeSnapshot(
            agility: 10, maxHp: 200, damageMin: 1, damageMax: 1,
            characterClass: CharacterClass.Warrior, name: "Attacker");
        var defender = MakeSnapshot(
            agility: 5, maxHp: 150, damageMin: 1, damageMax: 1,
            characterClass: CharacterClass.Warrior, name: "Defender");

        // boolSequence[true] -> attacker (higher agi) is the initiator, as before.
        var rng = new DeterministicRandomSource(
            intSequence: Enumerable.Repeat(1, strikes).ToArray(),
            percentSequence: Enumerable.Repeat(99, strikes * 2 + rageChecks).ToArray(),
            boolSequence: new[] { true });

        var result = CombatEngine.Resolve(attacker, defender, rng);

        Assert.Equal(CombatOutcome.Timeout, result.Outcome);
        Assert.Equal(CombatMaxTurns, result.Turns.Count);
        Assert.DoesNotContain(result.Turns, t => t.Action == CombatAction.RageStrike);
        Assert.Equal(CombatMaxTurns, result.Turns[^1].TurnNumber);
        Assert.Equal(CombatAction.Attack, result.Turns[^1].Action);
    }

    [Fact]
    public void Resolve_PvpWarriorVsWarrior_BothCanRageIndependently()
    {
        // Both Warriors, both fall below 50% MaxHp; both proc rage on their respective turns.
        //   A: MaxHp=60 dmg=2 agi=10 (initiator).
        //   D: MaxHp=60 dmg=2 agi=5.
        // Equal Strength (5) halves each rolled 2 -> floor(2*5/10)=1 mitigated, then the round
        // escalation (x1.25^(round-1)) scales that mitigated value up as the fight drags on. Over
        // 25 emitted turns both sides cross their 30 (=50% of 60) rage threshold:
        //   - D's HP drops below 30 first; on D's turn (iter 22 -> rage check at iter start hp 23<30)
        //     D rages, emitting a RageStrike on turn 23 (D->A, dmg 11).
        //   - A then crosses below 30 and rages, emitting a RageStrike on turn 25 (A->D, dmg 14),
        //     which is the killing blow (D 11 -> 0). Attacker wins.
        // Per-strike RNG order is dodge(99) + crit(99); a rage CHECK draws one extra percent (0 = proc)
        // only when the attacker's iteration-start HP is below the threshold.
        var attacker = MakeSnapshot(
            agility: 10, maxHp: 60, damageMin: 2, damageMax: 2,
            characterClass: CharacterClass.Warrior, name: "Attacker");
        var defender = MakeSnapshot(
            agility: 5, maxHp: 60, damageMin: 2, damageMax: 2,
            characterClass: CharacterClass.Warrior, name: "Defender");

        // 25 strikes -> 25 int rolls (all = 2). 52 percent draws: every dodge/crit = 99, except the
        // two rage-proc rolls at indices 44 and 49 which are 0 (one per combatant).
        // boolSequence[true] -> attacker (higher agi) is the initiator.
        const int rageRollFirstIndex = 44;
        const int rageRollSecondIndex = 49;
        var percents = Enumerable.Repeat(99, 52).ToArray();
        percents[rageRollFirstIndex] = 0;
        percents[rageRollSecondIndex] = 0;

        var rng = new DeterministicRandomSource(
            intSequence: Enumerable.Repeat(2, 25).ToArray(),
            boolSequence: new[] { true },
            percentSequence: percents);

        var result = CombatEngine.Resolve(attacker, defender, rng);

        Assert.Equal(CombatOutcome.AttackerWins, result.Outcome);
        Assert.Equal(25, result.Turns.Count);

        // Defender raged on turn 23 (result index 22).
        Assert.Equal(CombatAction.RageStrike, result.Turns[22].Action);
        Assert.Equal(defender.Id, result.Turns[22].AttackerId);
        Assert.Equal(attacker.Id, result.Turns[22].DefenderId);

        // Attacker raged on turn 25 (result index 24), the killing blow.
        Assert.Equal(CombatAction.RageStrike, result.Turns[24].Action);
        Assert.Equal(attacker.Id, result.Turns[24].AttackerId);
        Assert.Equal(defender.Id, result.Turns[24].DefenderId);
        Assert.Equal(0, result.Turns[24].DefenderHpAfter);

        // Exactly two rage strikes in this combat, one per combatant.
        Assert.Equal(2, result.Turns.Count(t => t.Action == CombatAction.RageStrike));
    }

    [Fact]
    public void Resolve_MagePierces_IgnoresDodgeAndArmor_LandsFullPostContestDamage()
    {
        // Mage attacker with a FORCED pierce (pierce percent = 0 < 50) against a defender that has
        // BOTH 100% dodge and 50% flat armor. The pierce bypasses dodge AND armor; only the stat
        // contest applies. Defender INT=0 makes the contest a no-op (100 * 40 / (40 + 0) = 100),
        // so the full 100 lands and the defender (HP=100) dies in one strike.
        var attacker = MakeSnapshot(
            agility: 5, intelligence: 40, maxHp: 100, damageMin: 100, damageMax: 100,
            characterClass: CharacterClass.Mage, primaryAttribute: PrimaryAttribute.Intelligence,
            armorPierceChancePercent: 50, name: "Mage");
        var defender = MakeSnapshot(
            agility: 10, intelligence: 0, maxHp: 100, damageMin: 1, damageMax: 1,
            characterClass: CharacterClass.Ranger, dodgeChancePercent: 100, armorPercent: 50,
            primaryAttribute: PrimaryAttribute.Agility, name: "Ranger");

        // boolSequence[true] -> Mage strikes first. Mage percent order: pierce(0 -> pierces, skips
        // dodge + armor), crit(99 -> no crit). A tight budget proves dodge was NOT rolled.
        var rng = new DeterministicRandomSource(
            intSequence: new[] { 100 },
            percentSequence: new[] { 0, 99 },
            boolSequence: new[] { true });

        var result = CombatEngine.Resolve(attacker, defender, rng);

        Assert.Equal(CombatOutcome.AttackerWins, result.Outcome);
        Assert.Single(result.Turns);
        Assert.Equal(CombatAction.Attack, result.Turns[0].Action);
        Assert.False(result.Turns[0].IsCritical);
        Assert.Equal(100, result.Turns[0].Damage);
        Assert.Equal(0, result.Turns[0].DefenderHpAfter);
    }

    [Fact]
    public void Resolve_MageDoesNotPierce_IsDodgedByHighDodgeDefender()
    {
        // Same Mage vs the same 100%-dodge Ranger, but the pierce roll FAILS (99 >= 50). The Mage
        // is then subject to the normal dodge check, which the 100%-dodge defender always wins.
        var attacker = MakeSnapshot(
            agility: 5, intelligence: 40, maxHp: 100, damageMin: 100, damageMax: 100,
            characterClass: CharacterClass.Mage, primaryAttribute: PrimaryAttribute.Intelligence,
            armorPierceChancePercent: 50, name: "Mage");
        var defender = MakeSnapshot(
            agility: 10, intelligence: 0, maxHp: 1000, damageMin: 1000, damageMax: 1000,
            characterClass: CharacterClass.Ranger, dodgeChancePercent: 100, armorPercent: 50,
            primaryAttribute: PrimaryAttribute.Agility, name: "Ranger");

        // boolSequence[true] -> Mage strikes first.
        // T1: Mage pierce(99 -> no pierce), dodge(0 < 100 -> DODGED). No int/crit drawn.
        // T2: Ranger->Mage dodge(99 -> Mage has dodge 0, no dodge), int(1000), crit(99). Mage dies.
        var rng = new DeterministicRandomSource(
            intSequence: new[] { 1000 },
            percentSequence: new[] { 99, 0, 99, 99 },
            boolSequence: new[] { true });

        var result = CombatEngine.Resolve(attacker, defender, rng);

        Assert.True(result.Turns.Count >= 1);
        Assert.Equal(CombatAction.Dodged, result.Turns[0].Action);
        Assert.Equal(attacker.Id, result.Turns[0].AttackerId);
        Assert.Equal(0, result.Turns[0].Damage);
    }

    [Fact]
    public void Resolve_MageDoesNotPierce_IsArmorReducedByFlatArmor()
    {
        // Mage with a FAILED pierce against a no-dodge, 50%-armor defender. The strike lands but the
        // flat armor halves the post-contest damage: 100 -> (stat contest no-op) -> *50% armor = 50.
        var attacker = MakeSnapshot(
            agility: 5, intelligence: 40, maxHp: 100, damageMin: 100, damageMax: 100,
            characterClass: CharacterClass.Mage, primaryAttribute: PrimaryAttribute.Intelligence,
            armorPierceChancePercent: 50, name: "Mage");
        var defender = MakeSnapshot(
            agility: 10, intelligence: 0, maxHp: 50, damageMin: 1, damageMax: 1,
            characterClass: CharacterClass.Warrior, dodgeChancePercent: 0, armorPercent: 50,
            primaryAttribute: PrimaryAttribute.Strength, name: "Warrior");

        // boolSequence[true] -> Mage strikes first. Mage percent order: pierce(99 -> no pierce),
        // dodge(99 vs 0 -> no dodge), crit(99 -> no crit). Damage 100 * 50% armor = 50. KO.
        var rng = new DeterministicRandomSource(
            intSequence: new[] { 100 },
            percentSequence: new[] { 99, 99, 99 },
            boolSequence: new[] { true });

        var result = CombatEngine.Resolve(attacker, defender, rng);

        Assert.Equal(CombatAction.Attack, result.Turns[0].Action);
        Assert.Equal(50, result.Turns[0].Damage);
        Assert.Equal(0, result.Turns[0].DefenderHpAfter);
    }

    [Fact]
    public void Resolve_NonMageAttacker_AlwaysSubjectToFlatArmor_NoPierceRoll()
    {
        // A Warrior attacker rolls NO pierce (pierce is Mage-only). Against a no-dodge, 50%-armor
        // defender the strike is armor-reduced: STR contest no-op (defender STR=0) -> 100, then
        // *50% armor = 50. The RNG budget has exactly dodge + crit (2 percents); if the engine
        // wrongly drew a pierce roll for a non-Mage, the queue would exhaust and throw.
        var attacker = MakeSnapshot(
            strength: 40, agility: 10, maxHp: 100, damageMin: 100, damageMax: 100,
            characterClass: CharacterClass.Warrior, primaryAttribute: PrimaryAttribute.Strength,
            name: "Warrior");
        var defender = MakeSnapshot(
            strength: 0, agility: 5, maxHp: 50, damageMin: 1, damageMax: 1,
            characterClass: CharacterClass.Ranger, dodgeChancePercent: 0, armorPercent: 50,
            primaryAttribute: PrimaryAttribute.Agility, name: "Ranger");

        // boolSequence[true] -> Warrior strikes first. Percent order (non-Mage): dodge(99 -> no
        // dodge), crit(99 -> no crit). Damage 100 * 50% armor = 50. KO.
        var rng = new DeterministicRandomSource(
            intSequence: new[] { 100 },
            percentSequence: new[] { 99, 99 },
            boolSequence: new[] { true });

        var result = CombatEngine.Resolve(attacker, defender, rng);

        Assert.Equal(CombatAction.Attack, result.Turns[0].Action);
        Assert.Equal(50, result.Turns[0].Damage);
        Assert.Equal(0, result.Turns[0].DefenderHpAfter);
    }
}
