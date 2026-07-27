namespace BackBase.API.IntegrationTests.Combat;

using BackBase.Domain.Constants;
using BackBase.Domain.Enums;
using BackBase.Domain.Services;
using BackBase.Domain.ValueObjects;
using DomainCharacter = BackBase.Domain.Entities.Character;
using DomainEnemy = BackBase.Domain.Entities.Enemy;

public sealed class CombatEngineTests
{
    private const int CombatMaxTurns = CombatConstants.MaxTurns;
    private static readonly DateTime TestNow = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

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
    public void Resolve_AttackerKillsDefenderInOneHit_ReturnsAttackerWins()
    {
        // Defender Strength = 0 so STR-vs-STR mitigation is a no-op (str / (str + 0) = 1).
        var attacker = MakeSnapshot(strength: 10, agility: 10, maxHp: 100, damageMin: 10, damageMax: 10, name: "Attacker");
        var defender = MakeSnapshot(strength: 0, agility: 5, maxHp: 5, damageMin: 1, damageMax: 1, name: "Defender");
        // Initiative is now a pure coin flip: boolSequence[true] makes the attacker strike first.
        var rng = new DeterministicRandomSource(
            intSequence: new[] { 10 },
            percentSequence: new[] { 99, 99 },
            boolSequence: new[] { true });

        var result = CombatEngine.Resolve(attacker, defender, rng);

        Assert.Equal(CombatOutcome.AttackerWins, result.Outcome);
        Assert.Equal(attacker.Id, result.WinnerId);
        Assert.Equal(CombatantKind.Character, result.WinnerKind);
        Assert.Single(result.Turns);
        Assert.Equal(attacker.Id, result.Turns[0].AttackerId);
        Assert.Equal(defender.Id, result.Turns[0].DefenderId);
        Assert.Equal(CombatAction.Attack, result.Turns[0].Action);
        Assert.False(result.Turns[0].IsCritical);
        Assert.Equal(10, result.Turns[0].Damage);
        Assert.Equal(0, result.Turns[0].DefenderHpAfter);
    }

    [Fact]
    public void Resolve_DefenderWinsAfterCounterAttack_ReturnsDefenderWins()
    {
        // Attacker Strength = 0 so the defender's counter-strike lands in full (str / (str + 0) = 1).
        var attacker = MakeSnapshot(strength: 0, agility: 5, maxHp: 10, damageMin: 3, damageMax: 3, name: "Attacker");
        var defender = MakeSnapshot(strength: 15, agility: 10, maxHp: 10, damageMin: 15, damageMax: 15, name: "Defender");
        // boolSequence[false] -> defender strikes first (D->A), as the old agility tiebreak did.
        var rng = new DeterministicRandomSource(
            intSequence: new[] { 15 },
            percentSequence: new[] { 99, 99 },
            boolSequence: new[] { false });

        var result = CombatEngine.Resolve(attacker, defender, rng);

        Assert.Equal(CombatOutcome.DefenderWins, result.Outcome);
        Assert.Equal(defender.Id, result.WinnerId);
        Assert.Equal(CombatantKind.Character, result.WinnerKind);
        Assert.Single(result.Turns);
        Assert.Equal(defender.Id, result.Turns[0].AttackerId);
        Assert.Equal(attacker.Id, result.Turns[0].DefenderId);
        Assert.Equal(0, result.Turns[0].DefenderHpAfter);
    }

    [Fact]
    public void Resolve_CritForced_AppliesCritMultiplier()
    {
        // Defender Strength = 0 so the crit (10 * 200% = 20) lands in full, unmitigated.
        var attacker = MakeSnapshot(
            strength: 10,
            agility: 10,
            maxHp: 100,
            damageMin: 10,
            damageMax: 10,
            critChance: 100,
            critDamage: 200,
            name: "Attacker");
        var defender = MakeSnapshot(strength: 0, agility: 5, maxHp: 20, damageMin: 1, damageMax: 1, name: "Defender");
        // boolSequence[true] -> attacker strikes first, as before.
        var rng = new DeterministicRandomSource(
            intSequence: new[] { 10 },
            percentSequence: new[] { 99, 0 },
            boolSequence: new[] { true });

        var result = CombatEngine.Resolve(attacker, defender, rng);

        Assert.Equal(CombatOutcome.AttackerWins, result.Outcome);
        Assert.Single(result.Turns);
        Assert.Equal(CombatAction.Attack, result.Turns[0].Action);
        Assert.True(result.Turns[0].IsCritical);
        Assert.Equal(20, result.Turns[0].Damage);
        Assert.Equal(0, result.Turns[0].DefenderHpAfter);
    }

    [Fact]
    public void Resolve_InitiativeCoinFlipTrue_AttackerStartsFirst_IgnoresAgility()
    {
        // Initiative is now a pure coin flip — NO agility/level advantage. Even though the defender
        // has higher agility, boolSequence[true] makes the Resolve-arg ATTACKER strike first.
        var attacker = MakeSnapshot(agility: 5, level: 5, maxHp: 100, damageMin: 100, damageMax: 100, name: "Attacker");
        var defender = MakeSnapshot(agility: 10, level: 1, maxHp: 100, damageMin: 100, damageMax: 100, name: "Defender");
        var rng = new DeterministicRandomSource(
            intSequence: Enumerable.Repeat(100, CombatMaxTurns).ToArray(),
            percentSequence: Enumerable.Repeat(99, CombatMaxTurns * 3).ToArray(),
            boolSequence: new[] { true });

        var result = CombatEngine.Resolve(attacker, defender, rng);

        Assert.True(result.Turns.Count >= 1);
        Assert.Equal(attacker.Id, result.Turns[0].AttackerId);
        Assert.Equal(defender.Id, result.Turns[0].DefenderId);
    }

    [Fact]
    public void Resolve_InitiativeCoinFlipFalse_DefenderStartsFirst_IgnoresLevel()
    {
        // Pure coin flip again: boolSequence[false] makes the DEFENDER strike first regardless of
        // the attacker's higher level (level no longer grants initiative).
        var attacker = MakeSnapshot(agility: 5, level: 5, maxHp: 100, damageMin: 100, damageMax: 100, name: "Attacker");
        var defender = MakeSnapshot(agility: 5, level: 3, maxHp: 100, damageMin: 100, damageMax: 100, name: "Defender");
        var rng = new DeterministicRandomSource(
            intSequence: Enumerable.Repeat(100, CombatMaxTurns).ToArray(),
            percentSequence: Enumerable.Repeat(99, CombatMaxTurns * 3).ToArray(),
            boolSequence: new[] { false });

        var result = CombatEngine.Resolve(attacker, defender, rng);

        Assert.True(result.Turns.Count >= 1);
        Assert.Equal(defender.Id, result.Turns[0].AttackerId);
        Assert.Equal(attacker.Id, result.Turns[0].DefenderId);
    }

    [Fact]
    public void Resolve_MaxTurnsReached_ReturnsTimeoutWithHighestHpWinner()
    {
        // Both Warriors (default, str=5). STR-vs-STR mitigation floors each 1-damage strike to
        // floor(1 * 5/10) = 0, so round escalation has nothing to scale and every strike clamps to 1.
        // Over MaxTurns (60) turns: defender takes 30 hits (500 - 30 = 470), attacker takes 30 (1000 - 30 = 970).
        // Neither falls below its 50% rage threshold (250/500), so no rage rolls are consumed.
        var attacker = MakeSnapshot(agility: 10, maxHp: 1000, damageMin: 1, damageMax: 1, name: "Attacker");
        var defender = MakeSnapshot(agility: 5, maxHp: 500, damageMin: 1, damageMax: 1, name: "Defender");
        // boolSequence[true] -> attacker is the initiator; on timeout the higher-HP side (attacker) wins.
        var rng = new DeterministicRandomSource(
            intSequence: Enumerable.Repeat(1, CombatMaxTurns).ToArray(),
            percentSequence: Enumerable.Repeat(99, CombatMaxTurns * 2).ToArray(),
            boolSequence: new[] { true });

        var result = CombatEngine.Resolve(attacker, defender, rng);

        Assert.Equal(CombatOutcome.Timeout, result.Outcome);
        Assert.Equal(attacker.Id, result.WinnerId);
        Assert.Equal(CombatantKind.Character, result.WinnerKind);
        Assert.Equal(CombatMaxTurns, result.Turns.Count);
    }

    [Fact]
    public void Resolve_TimeoutWithEqualHp_AttackerWins()
    {
        // Both Warriors, both at 1000 HP. STR-vs-STR mitigation floors each strike to 1 (see above),
        // so over MaxTurns (60) turns neither drops below its 50% threshold.
        // boolSequence[true] -> attacker is the initiator, so it takes one fewer hit and ends with
        // strictly higher HP; the timeout winner is therefore the attacker.
        var attacker = MakeSnapshot(agility: 5, level: 1, maxHp: 1000, damageMin: 1, damageMax: 1, name: "Attacker");
        var defender = MakeSnapshot(agility: 5, level: 1, maxHp: 1000, damageMin: 1, damageMax: 1, name: "Defender");
        var rng = new DeterministicRandomSource(
            intSequence: Enumerable.Repeat(1, CombatMaxTurns).ToArray(),
            percentSequence: Enumerable.Repeat(99, CombatMaxTurns * 2).ToArray(),
            boolSequence: new[] { true });

        var result = CombatEngine.Resolve(attacker, defender, rng);

        Assert.Equal(CombatOutcome.Timeout, result.Outcome);
        Assert.Equal(attacker.Id, result.WinnerId);
        Assert.Equal(CombatMaxTurns, result.Turns.Count);
    }

    [Fact]
    public void FromCharacter_BuildsSnapshotWithCalculatedStats()
    {
        var character = DomainCharacter.Create("Hero", CharacterClass.Warrior, Guid.NewGuid(), TestNow);

        var snapshot = CombatantSnapshot.FromCharacter(character);

        Assert.Equal(CombatantKind.Character, snapshot.Kind);
        Assert.Equal(character.Id, snapshot.Id);
        Assert.Equal("Hero", snapshot.Name);
        Assert.True(snapshot.MaxHp > 0);
        Assert.True(snapshot.DamageRange.Min > 0);
        Assert.True(snapshot.Agility >= 1);
        Assert.Equal(CharacterClass.Warrior, snapshot.Class);
        Assert.Equal(CharacterClassDefinitions.Profiles[CharacterClass.Warrior].DodgeChancePercent, snapshot.DodgeChancePercent);
        Assert.Equal(CharacterClassDefinitions.Profiles[CharacterClass.Warrior].PrimaryAttribute, snapshot.PrimaryAttribute);
        Assert.True(snapshot.Strength >= 1);
        Assert.True(snapshot.Intelligence >= 1);
        Assert.Equal(snapshot.Strength, snapshot.AttributeValue(PrimaryAttribute.Strength));
    }

    [Fact]
    public void FromEnemy_BuildsSnapshotWithCalculatedStats()
    {
        var enemy = DomainEnemy.Create(
            "Goblin",
            "A scrawny goblin.",
            CharacterClass.Warrior,
            level: 3,
            strengthLevel: 2,
            agilityLevel: 2,
            intelligenceLevel: 2,
            critChanceLevel: 1,
            armor: 50);

        var snapshot = CombatantSnapshot.FromEnemy(enemy);

        Assert.Equal(CombatantKind.Enemy, snapshot.Kind);
        Assert.Equal(enemy.Id, snapshot.Id);
        Assert.Equal("Goblin", snapshot.Name);
        Assert.Equal(enemy.Level, snapshot.Level);
        Assert.True(snapshot.MaxHp > 0);
        Assert.True(snapshot.DamageRange.Min > 0);
        Assert.True(snapshot.Agility >= 1);
        Assert.Equal(CharacterClass.Warrior, snapshot.Class);
        Assert.Equal(CharacterClassDefinitions.Profiles[CharacterClass.Warrior].DodgeChancePercent, snapshot.DodgeChancePercent);
        Assert.Equal(CharacterClassDefinitions.Profiles[CharacterClass.Warrior].PrimaryAttribute, snapshot.PrimaryAttribute);
        Assert.True(snapshot.Strength >= 1);
        Assert.True(snapshot.Intelligence >= 1);
        Assert.Equal(snapshot.Strength, snapshot.AttributeValue(PrimaryAttribute.Strength));
    }
}
