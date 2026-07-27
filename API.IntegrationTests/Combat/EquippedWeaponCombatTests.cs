namespace BackBase.API.IntegrationTests.Combat;

using System.Net;
using System.Net.Http.Json;
using BackBase.API.DTOs;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Domain.Constants;
using BackBase.Domain.Enums;

[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class EquippedWeaponCombatTests : IntegrationTestBase
{
    // Seeded enemy: Goblin Grunt — Warrior lvl 1.
    private static readonly Guid SeededEnemyId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");

    public EquippedWeaponCombatTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task PveCombat_AttackerDamageReflectsEquippedWeapon_HigherThanUnarmed()
    {
        // Arrange — fight FIRST with no weapon, then with an equipped weapon, and compare snapshots.
        // Mage is used because its weapon damage multiplier (6.0x) makes the equipped weapon's range
        // strictly dominate the unarmed default even at level 1 with Legendary rarity.
        var (ownerClient, character) = await CreateTesterClientWithCharacterAsync(CharacterClass.Mage);

        var unarmedResponse = await ownerClient.PostAsJsonAsync(
            TestConstants.Urls.CombatPve,
            new StartPveCombatRequestDto(SeededEnemyId));
        Assert.Equal(HttpStatusCode.Created, unarmedResponse.StatusCode);
        var unarmedBody = await unarmedResponse.Content.ReadFromJsonAsync<CombatResponseDto>(JsonOptions);
        Assert.NotNull(unarmedBody);
        var unarmedDamageMax = unarmedBody.Attacker.DamageMax;

        // Equip a high-rarity Weapon -> its damage range is significantly above the unarmed default.
        var weapon = await GrantItemAsync(ownerClient, character.Id, ItemRarity.Legendary, ItemSlot.Weapon);
        Assert.NotNull(weapon.WeaponDamage);
        Assert.True(
            weapon.WeaponDamage!.Max > DerivedStatsFormulas.UnarmedWeaponDamageMax,
            $"Granted Legendary weapon max ({weapon.WeaponDamage.Max}) must exceed the unarmed default ({DerivedStatsFormulas.UnarmedWeaponDamageMax}) for this test to be meaningful.");

        var equip = await ownerClient.PatchAsync(EquipUrl(weapon.Id), content: null);
        Assert.Equal(HttpStatusCode.NoContent, equip.StatusCode);

        // Act — fight again with the equipped weapon.
        var armedResponse = await ownerClient.PostAsJsonAsync(
            TestConstants.Urls.CombatPve,
            new StartPveCombatRequestDto(SeededEnemyId));

        // Assert — the attacker's snapshot DamageMax must be strictly greater than in the unarmed run.
        Assert.Equal(HttpStatusCode.Created, armedResponse.StatusCode);
        var armedBody = await armedResponse.Content.ReadFromJsonAsync<CombatResponseDto>(JsonOptions);
        Assert.NotNull(armedBody);

        Assert.Equal(character.Id, armedBody.Attacker.Id);
        Assert.True(
            armedBody.Attacker.DamageMax > unarmedDamageMax,
            $"Armed attacker DamageMax ({armedBody.Attacker.DamageMax}) must exceed unarmed DamageMax ({unarmedDamageMax}).");
    }

    private static string EquipUrl(Guid itemId) => $"{TestConstants.Urls.ItemsBase}/{itemId}/equip";
}
