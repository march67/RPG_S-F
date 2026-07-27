namespace BackBase.API.IntegrationTests.Enemy;

using System.Net;
using System.Net.Http.Json;
using BackBase.API.DTOs;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;

[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class GetAllEnemiesTests : IntegrationTestBase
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

    public GetAllEnemiesTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task GetAllEnemies_AuthenticatedRequest_Returns200_WithAll8SeededEnemies()
    {
        // Arrange
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.EnemiesBase);

        // Assert -- 200 OK with all 8 seeded enemies
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<List<EnemyResponseDto>>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(AllSeededEnemyIds.Length, body.Count);

        var returnedIds = body.Select(e => e.Id).ToHashSet();
        foreach (var seededId in AllSeededEnemyIds)
        {
            Assert.Contains(seededId, returnedIds);
        }

        foreach (var enemy in body)
        {
            Assert.False(string.IsNullOrWhiteSpace(enemy.Name),
                $"Enemy {enemy.Id} returned an empty Name.");
            Assert.True(enemy.Hp > 0,
                $"Enemy {enemy.Id} ({enemy.Name}) returned a non-positive Hp ({enemy.Hp}).");
        }

        // Ordering: ascending by Level then by Name.
        for (var i = 1; i < body.Count; i++)
        {
            var previous = body[i - 1];
            var current = body[i];
            var isLevelMonotonic = previous.Level <= current.Level;
            Assert.True(isLevelMonotonic,
                $"Expected ascending Level order. Got {previous.Name} (Lv{previous.Level}) before {current.Name} (Lv{current.Level}).");

            if (previous.Level == current.Level)
            {
                Assert.True(string.CompareOrdinal(previous.Name, current.Name) <= 0,
                    $"Expected ascending Name order within Level {previous.Level}. Got {previous.Name} before {current.Name}.");
            }
        }

        Assert.Equal("Goblin Grunt", body.First().Name);
        Assert.Equal("Arcane Adept", body.Last().Name);
    }

    [Fact]
    public async Task GetAllEnemies_NoToken_Returns401()
    {
        // Act -- no Authorization header
        var response = await Client.GetAsync(TestConstants.Urls.EnemiesBase);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
