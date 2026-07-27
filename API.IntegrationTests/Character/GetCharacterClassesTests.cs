namespace BackBase.API.IntegrationTests.Character;

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BackBase.API.DTOs;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Domain.Enums;

[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class GetCharacterClassesTests : IntegrationTestBase
{
    private const int ExpectedClassCount = 3;

    private const string WarriorTechniqueName = "Rage";
    private const string WarriorTechniqueDescription = "Below 50% HP, 50% chance to strike twice";
    private const string RangerTechniqueName = "Evasion";
    private const string RangerTechniqueDescription = "Chance to dodge incoming attacks";
    private const string MageTechniqueName = "Precise Strike";
    private const string MageTechniqueDescription = "50% chance per attack to ignore both armor and dodge";

    public GetCharacterClassesTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task GetClasses_Anonymous_Returns401()
    {
        // Arrange -- fresh anonymous client (no Authorization header)
        var anonymousClient = Factory.CreateClient();

        // Act
        var response = await anonymousClient.GetAsync(TestConstants.Urls.CharacterClasses);

        // Assert -- Issue #515 replaced [AllowAnonymous] with [Authorize]
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetClasses_Authenticated_Returns200WithThreeClasses()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.CharacterClasses);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<IReadOnlyList<CharacterClassResponseDto>>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(ExpectedClassCount, body.Count);
    }

    [Fact]
    public async Task GetClasses_Authenticated_ShapeIsComplete()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.CharacterClasses);

        // Assert -- each class entry is fully populated, including a valid Technique block
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<IReadOnlyList<CharacterClassResponseDto>>(JsonOptions);
        Assert.NotNull(body);

        foreach (var classDto in body)
        {
            Assert.False(string.IsNullOrWhiteSpace(classDto.Description));
            Assert.True(classDto.BaseStrength >= 0);
            Assert.True(classDto.BaseAgility >= 0);
            Assert.True(classDto.BaseIntelligence >= 0);

            // Technique block (Issue #510) must be present and fully populated
            Assert.NotNull(classDto.Technique);
            Assert.False(string.IsNullOrWhiteSpace(classDto.Technique.Name));
            Assert.False(string.IsNullOrWhiteSpace(classDto.Technique.Description));
        }
    }

    [Fact]
    public async Task GetClasses_Authenticated_TechniqueContentMatchesPerClass()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.CharacterClasses);

        // Assert -- each class exposes the exact technique Name + Description (Issue #510)
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<IReadOnlyList<CharacterClassResponseDto>>(JsonOptions);
        Assert.NotNull(body);

        var warrior = body.Single(c => c.Class == CharacterClass.Warrior);
        Assert.NotNull(warrior.Technique);
        Assert.Equal(WarriorTechniqueName, warrior.Technique.Name);
        Assert.Equal(WarriorTechniqueDescription, warrior.Technique.Description);

        var ranger = body.Single(c => c.Class == CharacterClass.Ranger);
        Assert.NotNull(ranger.Technique);
        Assert.Equal(RangerTechniqueName, ranger.Technique.Name);
        Assert.Equal(RangerTechniqueDescription, ranger.Technique.Description);

        var mage = body.Single(c => c.Class == CharacterClass.Mage);
        Assert.NotNull(mage.Technique);
        Assert.Equal(MageTechniqueName, mage.Technique.Name);
        Assert.Equal(MageTechniqueDescription, mage.Technique.Description);
    }

    [Fact]
    public async Task GetClasses_Authenticated_ResponseDoesNotExposeKeyNameOrBaseStats()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.CharacterClasses);

        // Assert -- regression guard: Issue #515 removed 'key'/'name' and Issue #510 removed 'baseStats'
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var rawJson = await response.Content.ReadAsStringAsync();

        using var document = JsonDocument.Parse(rawJson);
        Assert.Equal(JsonValueKind.Array, document.RootElement.ValueKind);
        Assert.Equal(ExpectedClassCount, document.RootElement.GetArrayLength());

        foreach (var classElement in document.RootElement.EnumerateArray())
        {
            Assert.False(
                classElement.TryGetProperty("key", out _),
                "The 'key' property must not be present on a class entry (Issue #515 removed it).");
            Assert.False(
                classElement.TryGetProperty("name", out _),
                "The 'name' property must not be present on a class entry (Issue #515 removed it).");
            Assert.False(
                classElement.TryGetProperty("baseStats", out _),
                "The 'baseStats' property must not be present on a class entry (Issue #510 removed it).");

            // Technique must still be present so the removals did not break the new shape
            Assert.True(
                classElement.TryGetProperty("technique", out var technique),
                "The 'technique' property must be present on every class entry.");
            Assert.Equal(JsonValueKind.Object, technique.ValueKind);
            Assert.True(technique.TryGetProperty("name", out _));
            Assert.True(technique.TryGetProperty("description", out _));
        }
    }
}
