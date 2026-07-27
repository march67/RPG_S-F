namespace BackBase.API.IntegrationTests.Guild;

using BackBase.API.IntegrationTests.Fixtures;
using BackBase.Application.Constants;
using BackBase.Application.Exceptions;
using BackBase.Domain.Enums;
using BackBase.Domain.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using DomainGuild = BackBase.Domain.Entities.Guild;

[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class GuildRepositoryTests : IntegrationTestBase
{
    private static readonly DateTime TestNow = new(2026, 7, 6, 12, 0, 0, DateTimeKind.Utc);

    public GuildRepositoryTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task AddAsync_PersistsGuildAndChiefMembership()
    {
        // Arrange
        var (founderId, _, _, _) = await RegisterAndLoginUserAsync();
        var uniqueName = GenerateUniqueGuildName("Persist");
        var guild = DomainGuild.Create(uniqueName, "Elite squad", founderId, TestNow);

        // Act
        using (var addScope = Factory.Services.CreateScope())
        {
            var repository = addScope.ServiceProvider.GetRequiredService<IGuildRepository>();
            await repository.AddAsync(guild, CancellationToken.None);
        }

        // Assert — read back in a fresh scope
        using var readScope = Factory.Services.CreateScope();
        var readRepository = readScope.ServiceProvider.GetRequiredService<IGuildRepository>();
        var persisted = await readRepository.GetByIdWithMembersAsync(guild.Id, CancellationToken.None);

        Assert.NotNull(persisted);
        Assert.Equal(guild.Id, persisted.Id);
        Assert.Equal(uniqueName, persisted.Name);
        Assert.Equal(DomainGuild.NormalizeName(uniqueName), persisted.NormalizedName);
        Assert.Equal("Elite squad", persisted.Description);
        Assert.Single(persisted.Memberships);

        var chief = persisted.Memberships.Single();
        Assert.Equal(founderId, chief.UserId);
        Assert.Equal(GuildRole.Chief, chief.Role);
        Assert.Equal(guild.Id, chief.GuildId);
    }

    [Fact]
    public async Task AddAsync_DuplicateNormalizedName_ThrowsConflictException_WithNameAlreadyTakenMessage()
    {
        // Arrange — two distinct users
        var (userOneId, _, _, _) = await RegisterAndLoginUserAsync();
        var (userTwoId, _, _, _) = await RegisterAndLoginUserAsync();
        var sharedName = GenerateUniqueGuildName("Dup");
        var first = DomainGuild.Create(sharedName, null, userOneId, TestNow);
        var second = DomainGuild.Create(sharedName.ToLowerInvariant(), null, userTwoId, TestNow);

        using (var firstScope = Factory.Services.CreateScope())
        {
            var firstRepository = firstScope.ServiceProvider.GetRequiredService<IGuildRepository>();
            await firstRepository.AddAsync(first, CancellationToken.None);
        }

        // Act + Assert
        using var secondScope = Factory.Services.CreateScope();
        var secondRepository = secondScope.ServiceProvider.GetRequiredService<IGuildRepository>();
        var exception = await Assert.ThrowsAsync<ConflictException>(() =>
            secondRepository.AddAsync(second, CancellationToken.None));

        Assert.Equal(GuildErrorMessages.NameAlreadyTaken, exception.Message);
    }

    [Fact]
    public async Task AddAsync_SameUserJoinsSecondGuild_ThrowsConflictException_WithUserAlreadyInGuildMessage()
    {
        // Arrange — one user founding two different guilds
        var (userId, _, _, _) = await RegisterAndLoginUserAsync();
        var first = DomainGuild.Create(GenerateUniqueGuildName("First"), null, userId, TestNow);
        var second = DomainGuild.Create(GenerateUniqueGuildName("Second"), null, userId, TestNow);

        using (var firstScope = Factory.Services.CreateScope())
        {
            var firstRepository = firstScope.ServiceProvider.GetRequiredService<IGuildRepository>();
            await firstRepository.AddAsync(first, CancellationToken.None);
        }

        // Act + Assert — inserting the second guild triggers the unique index on GuildMemberships.UserId
        using var secondScope = Factory.Services.CreateScope();
        var secondRepository = secondScope.ServiceProvider.GetRequiredService<IGuildRepository>();
        var exception = await Assert.ThrowsAsync<ConflictException>(() =>
            secondRepository.AddAsync(second, CancellationToken.None));

        Assert.Equal(GuildErrorMessages.UserAlreadyInGuild, exception.Message);
    }

    [Fact]
    public async Task GetByIdWithMembersAsync_ReturnsGuildWithMemberships()
    {
        // Arrange
        var (founderId, _, _, _) = await RegisterAndLoginUserAsync();
        var guild = DomainGuild.Create(GenerateUniqueGuildName("ById"), null, founderId, TestNow);

        using (var addScope = Factory.Services.CreateScope())
        {
            var repository = addScope.ServiceProvider.GetRequiredService<IGuildRepository>();
            await repository.AddAsync(guild, CancellationToken.None);
        }

        // Act
        using var scope = Factory.Services.CreateScope();
        var readRepository = scope.ServiceProvider.GetRequiredService<IGuildRepository>();
        var result = await readRepository.GetByIdWithMembersAsync(guild.Id, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(guild.Id, result.Id);
        Assert.Single(result.Memberships);
        Assert.Equal(founderId, result.Memberships.Single().UserId);
    }

    [Fact]
    public async Task GetByIdWithMembersAsync_ReturnsNull_WhenGuildDoesNotExist()
    {
        // Arrange
        var randomId = Guid.NewGuid();

        // Act
        using var scope = Factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IGuildRepository>();
        var result = await repository.GetByIdWithMembersAsync(randomId, CancellationToken.None);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task GetByUserIdWithMembersAsync_ReturnsGuild_WhenUserIsMember()
    {
        // Arrange
        var (founderId, _, _, _) = await RegisterAndLoginUserAsync();
        var guild = DomainGuild.Create(GenerateUniqueGuildName("ByUser"), null, founderId, TestNow);

        using (var addScope = Factory.Services.CreateScope())
        {
            var repository = addScope.ServiceProvider.GetRequiredService<IGuildRepository>();
            await repository.AddAsync(guild, CancellationToken.None);
        }

        // Act
        using var scope = Factory.Services.CreateScope();
        var readRepository = scope.ServiceProvider.GetRequiredService<IGuildRepository>();
        var result = await readRepository.GetByUserIdWithMembersAsync(founderId, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(guild.Id, result.Id);
        Assert.Contains(result.Memberships, m => m.UserId == founderId);
    }

    [Fact]
    public async Task GetByUserIdWithMembersAsync_ReturnsNull_WhenUserIsNotInAnyGuild()
    {
        // Arrange
        var (userId, _, _, _) = await RegisterAndLoginUserAsync();

        // Act
        using var scope = Factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IGuildRepository>();
        var result = await repository.GetByUserIdWithMembersAsync(userId, CancellationToken.None);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task ExistsByNormalizedNameAsync_ReturnsTrue_WhenNameStoredInAnyCasing()
    {
        // Arrange
        var (founderId, _, _, _) = await RegisterAndLoginUserAsync();
        var name = GenerateUniqueGuildName("Exists");
        var guild = DomainGuild.Create(name, null, founderId, TestNow);

        using (var addScope = Factory.Services.CreateScope())
        {
            var repository = addScope.ServiceProvider.GetRequiredService<IGuildRepository>();
            await repository.AddAsync(guild, CancellationToken.None);
        }

        // Act — pass the same name in a different casing, normalized via the entity helper
        using var scope = Factory.Services.CreateScope();
        var readRepository = scope.ServiceProvider.GetRequiredService<IGuildRepository>();
        var exists = await readRepository.ExistsByNormalizedNameAsync(
            DomainGuild.NormalizeName(name.ToLowerInvariant()),
            CancellationToken.None);

        // Assert
        Assert.True(exists);
    }

    [Fact]
    public async Task ExistsByNormalizedNameAsync_ReturnsFalse_WhenNameNotStored()
    {
        // Arrange
        var ghostName = DomainGuild.NormalizeName(GenerateUniqueGuildName("Ghost"));

        // Act
        using var scope = Factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IGuildRepository>();
        var exists = await repository.ExistsByNormalizedNameAsync(ghostName, CancellationToken.None);

        // Assert
        Assert.False(exists);
    }

    [Fact]
    public async Task IsUserInAnyGuildAsync_ReturnsTrue_WhenUserIsMember()
    {
        // Arrange
        var (founderId, _, _, _) = await RegisterAndLoginUserAsync();
        var guild = DomainGuild.Create(GenerateUniqueGuildName("Any"), null, founderId, TestNow);

        using (var addScope = Factory.Services.CreateScope())
        {
            var repository = addScope.ServiceProvider.GetRequiredService<IGuildRepository>();
            await repository.AddAsync(guild, CancellationToken.None);
        }

        // Act
        using var scope = Factory.Services.CreateScope();
        var readRepository = scope.ServiceProvider.GetRequiredService<IGuildRepository>();
        var isInGuild = await readRepository.IsUserInAnyGuildAsync(founderId, CancellationToken.None);

        // Assert
        Assert.True(isInGuild);
    }

    [Fact]
    public async Task IsUserInAnyGuildAsync_ReturnsFalse_WhenUserIsNotMember()
    {
        // Arrange
        var (userId, _, _, _) = await RegisterAndLoginUserAsync();

        // Act
        using var scope = Factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IGuildRepository>();
        var isInGuild = await repository.IsUserInAnyGuildAsync(userId, CancellationToken.None);

        // Assert
        Assert.False(isInGuild);
    }

    [Fact]
    public async Task IsUserInGuildAsync_ReturnsTrue_WhenUserIsMemberOfThatGuild()
    {
        // Arrange
        var (founderId, _, _, _) = await RegisterAndLoginUserAsync();
        var guild = DomainGuild.Create(GenerateUniqueGuildName("In"), null, founderId, TestNow);

        using (var addScope = Factory.Services.CreateScope())
        {
            var repository = addScope.ServiceProvider.GetRequiredService<IGuildRepository>();
            await repository.AddAsync(guild, CancellationToken.None);
        }

        // Act
        using var scope = Factory.Services.CreateScope();
        var readRepository = scope.ServiceProvider.GetRequiredService<IGuildRepository>();
        var isInGuild = await readRepository.IsUserInGuildAsync(founderId, guild.Id, CancellationToken.None);

        // Assert
        Assert.True(isInGuild);
    }

    [Fact]
    public async Task IsUserInGuildAsync_ReturnsFalse_WhenUserIsInDifferentGuild()
    {
        // Arrange — two users, two guilds, cross-check
        var (userOneId, _, _, _) = await RegisterAndLoginUserAsync();
        var (userTwoId, _, _, _) = await RegisterAndLoginUserAsync();
        var guildOne = DomainGuild.Create(GenerateUniqueGuildName("One"), null, userOneId, TestNow);
        var guildTwo = DomainGuild.Create(GenerateUniqueGuildName("Two"), null, userTwoId, TestNow);

        using (var addScope = Factory.Services.CreateScope())
        {
            var repository = addScope.ServiceProvider.GetRequiredService<IGuildRepository>();
            await repository.AddAsync(guildOne, CancellationToken.None);
            await repository.AddAsync(guildTwo, CancellationToken.None);
        }

        // Act — is userOne in guildTwo?
        using var scope = Factory.Services.CreateScope();
        var readRepository = scope.ServiceProvider.GetRequiredService<IGuildRepository>();
        var isInGuild = await readRepository.IsUserInGuildAsync(userOneId, guildTwo.Id, CancellationToken.None);

        // Assert
        Assert.False(isInGuild);
    }

    [Fact]
    public async Task IsUserInGuildAsync_ReturnsFalse_WhenUserHasNoGuild()
    {
        // Arrange
        var (userId, _, _, _) = await RegisterAndLoginUserAsync();
        var randomGuildId = Guid.NewGuid();

        // Act
        using var scope = Factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IGuildRepository>();
        var isInGuild = await repository.IsUserInGuildAsync(userId, randomGuildId, CancellationToken.None);

        // Assert
        Assert.False(isInGuild);
    }

    // Guild name max length = 30. Short prefix + 8 hex chars keeps total <= 30.
    private static string GenerateUniqueGuildName(string prefix)
    {
        var trimmed = prefix.Length > 20 ? prefix[..20] : prefix;
        return $"{trimmed}{Guid.NewGuid().ToString("N")[..8]}";
    }
}
