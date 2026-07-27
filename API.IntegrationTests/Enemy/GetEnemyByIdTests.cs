namespace BackBase.API.IntegrationTests.Enemy;

using System.Net;
using System.Net.Http.Json;
using BackBase.API.DTOs;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Application.Constants;
using BackBase.Application.Queries.GetEnemyById;
using BackBase.Domain.Constants;
using BackBase.Domain.Enums;
using BackBase.Domain.Services;

[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class GetEnemyByIdTests : IntegrationTestBase
{
    // Seeded enemies (Infrastructure/Data/Configurations/EnemyConfiguration.cs HasData).
    private static readonly Guid GoblinGruntId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");
    private static readonly Guid ForestSneakId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000002");
    private static readonly Guid ApprenticeCultistId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000003");
    private static readonly Guid DireWolfId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000004");
    private static readonly Guid BanditMarksmanId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000005");
    private static readonly Guid FrostConjurerId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000006");
    private static readonly Guid VeteranBrigandId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000007");
    private static readonly Guid ArcaneAdeptId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000008");

    private static readonly Guid[] AllSeededEnemyIds =
    {
        GoblinGruntId,
        ForestSneakId,
        ApprenticeCultistId,
        DireWolfId,
        BanditMarksmanId,
        FrostConjurerId,
        VeteranBrigandId,
        ArcaneAdeptId
    };

    public GetEnemyByIdTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task GetEnemyById_SeededWarriorLvl1_Returns200_WithCorrectFields()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.EnemyById(GoblinGruntId));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<EnemyResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(GoblinGruntId, body.Id);
        Assert.Equal("Goblin Grunt", body.Name);
        Assert.False(string.IsNullOrWhiteSpace(body.Description));
        Assert.Equal(CharacterClass.Warrior, body.Class);
        Assert.Equal(1, body.Level);
        Assert.True(body.Hp > 0);
        Assert.NotNull(body.Damage);
        Assert.True(body.Damage.Min > 0);
        Assert.True(body.Damage.Max >= body.Damage.Min);
        Assert.True(body.CritChancePercent >= 0);
        Assert.True(body.CritDamagePercent >= DerivedStatsFormulas.CritDamageBaseFloorPercent);
    }

    [Fact]
    public async Task GetEnemyById_SeededRangerLvl2_Returns200_WithRangerPrimaryAttribute()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.EnemyById(ForestSneakId));

        // Assert -- Ranger primary attribute is Agility; the resolved Agility must dominate
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<EnemyResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(CharacterClass.Ranger, body.Class);
        Assert.Equal(2, body.Level);
        Assert.True(body.Agility > body.Strength,
            $"Ranger Agility ({body.Agility}) should exceed Strength ({body.Strength}).");
        Assert.True(body.Agility > body.Intelligence,
            $"Ranger Agility ({body.Agility}) should exceed Intelligence ({body.Intelligence}).");
    }

    [Fact]
    public async Task GetEnemyById_SeededMageLvl3_Returns200_WithMagePrimaryAttribute()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.EnemyById(ApprenticeCultistId));

        // Assert -- Mage primary attribute is Intelligence; the resolved Intelligence must dominate
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<EnemyResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(CharacterClass.Mage, body.Class);
        Assert.Equal(3, body.Level);
        Assert.True(body.Intelligence > body.Strength,
            $"Mage Intelligence ({body.Intelligence}) should exceed Strength ({body.Strength}).");
        Assert.True(body.Intelligence > body.Agility,
            $"Mage Intelligence ({body.Intelligence}) should exceed Agility ({body.Agility}).");
    }

    [Fact]
    public async Task GetEnemyById_NoToken_Returns401()
    {
        // Act -- no Authorization header
        var response = await Client.GetAsync(TestConstants.Urls.EnemyById(GoblinGruntId));

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetEnemyById_NonexistentId_Returns404()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.EnemyById(Guid.NewGuid()));

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.NotFound, body.Status);
        Assert.Equal(EnemyErrorMessages.EnemyNotFound, body.Detail);
    }

    [Fact]
    public async Task GetEnemyById_EmptyGuid_Returns400()
    {
        // Arrange -- Guid.Empty satisfies {id:guid} route constraint but trips NotEmpty() in the validator.
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.EnemyById(Guid.Empty));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ValidationErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.BadRequest, body.Status);
        Assert.True(body.Errors.ContainsKey(nameof(GetEnemyByIdQuery.Id)),
            $"Expected validation error key 'Id' in response. Got: [{string.Join(", ", body.Errors.Keys)}]");
        var idMessages = body.Errors[nameof(GetEnemyByIdQuery.Id)];
        Assert.Contains(EnemyErrorMessages.IdRequired, idMessages);
    }

    [Fact]
    public async Task GetEnemyById_AllSeededEnemies_AreFetchable()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act + Assert -- each of the 8 seeded enemies must be reachable
        foreach (var enemyId in AllSeededEnemyIds)
        {
            var response = await client.GetAsync(TestConstants.Urls.EnemyById(enemyId));
            Assert.True(
                response.StatusCode == HttpStatusCode.OK,
                $"Expected 200 for seeded enemy {enemyId}, got {(int)response.StatusCode}.");

            var body = await response.Content.ReadFromJsonAsync<EnemyResponseDto>(JsonOptions);
            Assert.NotNull(body);
            Assert.Equal(enemyId, body.Id);
            Assert.False(string.IsNullOrWhiteSpace(body.Name),
                $"Seeded enemy {enemyId} returned an empty Name.");
        }
    }

    [Fact]
    public async Task GetEnemyById_DerivedStats_CrossCheckWithCalculator()
    {
        // Arrange -- Goblin Grunt: Warrior, Lv1, Str=Agi=Int=Crit=1
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        const CharacterClass characterClass = CharacterClass.Warrior;
        const int level = 1;
        const int strengthLevel = 1;
        const int agilityLevel = 1;
        const int intelligenceLevel = 1;
        const int critChanceLevel = 1;

        // Act
        var response = await client.GetAsync(TestConstants.Urls.EnemyById(GoblinGruntId));

        // Assert -- recompute every derived stat from the raw seeded inputs and compare
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<EnemyResponseDto>(JsonOptions);
        Assert.NotNull(body);

        var (expectedStr, expectedAgi, expectedInt) = CharacterStatsCalculator.ResolveAttributes(
            characterClass, strengthLevel, agilityLevel, intelligenceLevel);
        var expectedHp = CharacterStatsCalculator.CalculateHp(characterClass, level, expectedStr);
        // Enemy displayed damage now derives from a level-scaled weapon (ResolveEnemyWeaponDamage),
        // not unarmed fists.
        var (enemyWeaponMin, enemyWeaponMax) = CharacterStatsCalculator.ResolveEnemyWeaponDamage(level);
        var expectedDamage = CharacterStatsCalculator.CalculateDamageRange(
            characterClass, level, expectedStr, expectedAgi, expectedInt,
            enemyWeaponMin, enemyWeaponMax);
        // Enemy armor now flows from the persisted Enemy.Armor (AB#796), clamped to the class cap.
        // Goblin Grunt is seeded with Armor = Warrior class cap (50%).
        const int goblinGruntSeededArmor = 50;
        var classCap = CharacterClassDefinitions.Profiles[characterClass].ArmorPercent;
        var expectedDefense = Math.Clamp(goblinGruntSeededArmor, 0, classCap);
        var expectedCritChance = CharacterStatsCalculator.CalculateCritChancePercent(
            level, critChanceLevel - 1);
        var expectedCritDamage = CharacterStatsCalculator.CalculateCritDamagePercent(
            level, expectedAgi, DerivedStatsFormulas.NoItemBonus);

        Assert.Equal(expectedStr, body.Strength);
        Assert.Equal(expectedAgi, body.Agility);
        Assert.Equal(expectedInt, body.Intelligence);
        Assert.Equal(expectedHp, body.Hp);
        Assert.Equal(expectedDamage.Min, body.Damage.Min);
        Assert.Equal(expectedDamage.Max, body.Damage.Max);
        Assert.Equal(expectedDefense, body.DefensePercent);
        Assert.Equal(expectedCritChance, body.CritChancePercent);
        Assert.Equal(expectedCritDamage, body.CritDamagePercent);
        Assert.Equal(DerivedStatsFormulas.HpFormulaTemplate, body.HpFormula);
        Assert.Equal(DerivedStatsFormulas.DamageFormulaTemplate, body.Damage.Formula);
        Assert.Equal(DerivedStatsFormulas.EnemyDefenseFormulaTemplate, body.DefenseFormula);
        Assert.Equal(DerivedStatsFormulas.CritChanceFormulaTemplate, body.CritChanceFormula);
        Assert.Equal(DerivedStatsFormulas.CritDamageFormulaTemplate, body.CritDamageFormula);
    }
}
