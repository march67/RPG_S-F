namespace BackBase.API.IntegrationTests.Fixtures;

using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using BackBase.API.DTOs;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Application.Constants;
using BackBase.Application.Interfaces;
using BackBase.Domain.Enums;
using BackBase.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

public abstract class IntegrationTestBase : IAsyncLifetime
{
    protected static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    protected readonly CustomWebApplicationFactory Factory;
    protected readonly HttpClient Client;

    private static int _userCounter;

    protected IntegrationTestBase(CustomWebApplicationFactory factory)
    {
        Factory = factory;
        Client = factory.CreateClient();
    }

    public virtual Task InitializeAsync() => Task.CompletedTask;

    public virtual Task DisposeAsync() => Task.CompletedTask;

    protected HttpClient CreateAuthenticatedClient(string jwtToken)
    {
        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", jwtToken);
        return client;
    }

    protected async Task<RegisterResponseDto> RegisterUserAsync(string email, string password)
    {
        var request = new RegisterRequestDto(email, password);
        var response = await Client.PostAsJsonAsync(TestConstants.Urls.Register, request);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<RegisterResponseDto>(JsonOptions))!;
    }

    protected async Task<LoginResponseDto> LoginUserAsync(string email, string password)
    {
        var request = new LoginRequestDto(email, password);
        var response = await Client.PostAsJsonAsync(TestConstants.Urls.Login, request);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<LoginResponseDto>(JsonOptions))!;
    }

    protected string GenerateUniqueEmail(string prefix = "u")
    {
        var counter = Interlocked.Increment(ref _userCounter);
        return $"{prefix}{counter}_{Guid.NewGuid().ToString("N")[..8]}@t.co";
    }

    protected async Task<(Guid UserId, string Email, string AccessToken, string RefreshToken)> RegisterAndLoginUserAsync(string? email = null, string password = TestConstants.ValidPassword)
    {
        email ??= GenerateUniqueEmail();
        var registration = await RegisterUserAsync(email, password);
        var login = await LoginUserAsync(email, password);
        return (registration.UserId, registration.Email, login.AccessToken, login.RefreshToken);
    }

    protected async Task<CharacterResponseDto> CreateCharacterAsync(
        HttpClient client,
        CharacterClass characterClass,
        string? name = null)
    {
        name ??= $"Hero{Guid.NewGuid().ToString("N")[..8]}";
        var response = await client.PostAsJsonAsync(
            TestConstants.Urls.CharactersBase,
            new CreateCharacterRequestDto(name, characterClass));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CharacterResponseDto>(JsonOptions))!;
    }

    protected async Task<(Guid UserId, HttpClient Client, string CharacterName)> RegisterUserWithCharacterAsync(
        string? characterName = null,
        CharacterClass characterClass = CharacterClass.Warrior)
    {
        var (userId, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var character = await CreateCharacterAsync(client, characterClass, characterName);
        return (userId, client, character.Name);
    }

    protected async Task<(Guid UserId, string Email, string AccessToken, string RefreshToken)> CreateUserWithRoleAsync(string role, string password = TestConstants.ValidPassword)
    {
        var email = GenerateUniqueEmail(role.ToLowerInvariant());
        var registration = await RegisterUserAsync(email, password);

        using var scope = Factory.Services.CreateScope();
        var identityService = scope.ServiceProvider.GetRequiredService<IIdentityService>();
        await identityService.ReplaceRoleAsync(registration.UserId, role);

        var login = await LoginUserAsync(email, password);
        return (registration.UserId, registration.Email, login.AccessToken, login.RefreshToken);
    }

    protected async Task<HttpClient> CreateAdminClientAsync()
    {
        var (_, _, accessToken, _) = await CreateUserWithRoleAsync(AppRoles.Admin);
        return CreateAuthenticatedClient(accessToken);
    }

    protected async Task<(HttpClient Client, CharacterResponseDto Character)> CreateTesterClientWithCharacterAsync(
        CharacterClass characterClass = CharacterClass.Warrior)
    {
        var (_, _, accessToken, _) = await CreateUserWithRoleAsync(AppRoles.Tester);
        var client = CreateAuthenticatedClient(accessToken);
        var character = await CreateCharacterAsync(client, characterClass);
        return (client, character);
    }

    protected async Task<HttpClient> CreateTesterClientWithoutCharacterAsync()
    {
        var (_, _, accessToken, _) = await CreateUserWithRoleAsync(AppRoles.Tester);
        return CreateAuthenticatedClient(accessToken);
    }

    protected async Task BanUserAsync(Guid userId, DateTime? bannedUntil = null)
    {
        bannedUntil ??= DateTime.UtcNow.AddDays(7);

        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Users
            .Where(u => u.Id == userId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(u => u.BannedUntil, bannedUntil));
    }

    protected async Task HardDeleteUserAsync(Guid userId)
    {
        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Users
            .Where(u => u.Id == userId)
            .ExecuteDeleteAsync();
    }

    protected async Task<ItemResponseDto> GrantItemAsync(
        HttpClient testerClient,
        Guid characterId,
        ItemRarity rarity = ItemRarity.Common,
        ItemSlot slot = ItemSlot.Helmet)
    {
        var response = await testerClient.PostAsJsonAsync(
            TestConstants.Urls.TestGrantItem(characterId),
            new TestGrantItemRequestDto(rarity, slot));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ItemResponseDto>(JsonOptions))!;
    }
}
