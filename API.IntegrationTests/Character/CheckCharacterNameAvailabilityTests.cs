namespace BackBase.API.IntegrationTests.Character;

using System.Net;
using System.Net.Http.Json;
using BackBase.API.DTOs;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Domain.Constants;
using BackBase.Domain.Enums;

[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class CheckCharacterNameAvailabilityTests : IntegrationTestBase
{
    public CheckCharacterNameAvailabilityTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task CheckNameAvailability_NameNotTaken_Returns200Available()
    {
        // Arrange -- auth user, brand-new unique name nobody owns
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var name = GenerateUniqueCharacterName("Free");

        // Act
        var response = await client.GetAsync(TestConstants.Urls.CharacterNameAvailability(name));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CharacterNameAvailabilityResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.True(body.IsAvailable);
        Assert.Equal(name, body.Name);
    }

    [Fact]
    public async Task CheckNameAvailability_NameTaken_Returns200Unavailable()
    {
        // Arrange -- create a character so its name is occupied
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var name = GenerateUniqueCharacterName("Taken");

        var createResponse = await client.PostAsJsonAsync(
            TestConstants.Urls.CharactersBase,
            new CreateCharacterRequestDto(name, CharacterClass.Warrior));
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        // Act -- check the exact name just created
        var response = await client.GetAsync(TestConstants.Urls.CharacterNameAvailability(name));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CharacterNameAvailabilityResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.False(body.IsAvailable);
        Assert.Equal(name, body.Name);
    }

    [Fact]
    public async Task CheckNameAvailability_NameTaken_CaseInsensitive_Returns200Unavailable()
    {
        // Arrange -- create "Hero{uniq}", names are normalized via Trim().ToUpperInvariant()
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var name = GenerateUniqueCharacterName("Hero");

        var createResponse = await client.PostAsJsonAsync(
            TestConstants.Urls.CharactersBase,
            new CreateCharacterRequestDto(name, CharacterClass.Warrior));
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        // Act -- check the lower-cased form, which collides on the normalized name
        var lowerCased = name.ToLowerInvariant();
        var response = await client.GetAsync(TestConstants.Urls.CharacterNameAvailability(lowerCased));

        // Assert -- unavailable, and Name echoes the trimmed raw input (NOT upper-cased)
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CharacterNameAvailabilityResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.False(body.IsAvailable);
        Assert.Equal(lowerCased, body.Name);
    }

    [Fact]
    public async Task CheckNameAvailability_NameTooShort_Returns400()
    {
        // Arrange -- 2 chars is below MinNameLength (3, trimmed)
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.CharacterNameAvailability("ab"));

        // Assert -- FluentValidation -> 400 with errors map keyed on Name
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ValidationErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.BadRequest, body.Status);
        Assert.Contains("Name", body.Errors.Keys);
    }

    [Fact]
    public async Task CheckNameAvailability_NameTooLong_Returns400()
    {
        // Arrange -- 17 chars exceeds MaxNameLength (16, trimmed)
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var tooLong = new string('a', CharacterConstants.MaxNameLength + 1);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.CharacterNameAvailability(tooLong));

        // Assert -- FluentValidation -> 400 with errors map keyed on Name
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ValidationErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal((int)HttpStatusCode.BadRequest, body.Status);
        Assert.Contains("Name", body.Errors.Keys);
    }

    [Fact]
    public async Task CheckNameAvailability_EmptyName_Returns400()
    {
        // Arrange -- auth user, empty query value (?name=)
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.CharacterNameAvailability(string.Empty));

        // Assert -- empty name is rejected; assert status firmly, body shape defensively
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ValidationErrorResponse>(JsonOptions);
        if (body is not null)
        {
            Assert.Equal((int)HttpStatusCode.BadRequest, body.Status);
            // Empty value may bind as empty string (NotEmpty fires on "Name") or as a binder error.
            Assert.NotEmpty(body.Errors);
        }
    }

    [Fact]
    public async Task CheckNameAvailability_NoToken_Returns401()
    {
        // Act -- base unauthenticated client, no Authorization header
        var response = await Client.GetAsync(
            TestConstants.Urls.CharacterNameAvailability(GenerateUniqueCharacterName("Anon")));

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // Name max length = 16. Short prefix + 8 hex chars keeps total <= 16.
    private static string GenerateUniqueCharacterName(string prefix)
    {
        var trimmed = prefix.Length > 7 ? prefix[..7] : prefix;
        return $"{trimmed}{Guid.NewGuid().ToString("N")[..8]}";
    }
}
