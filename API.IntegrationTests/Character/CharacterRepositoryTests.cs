namespace BackBase.API.IntegrationTests.Character;

using BackBase.API.IntegrationTests.Fixtures;
using BackBase.Application.Constants;
using BackBase.Application.Exceptions;
using BackBase.Domain.Constants;
using BackBase.Domain.Enums;
using BackBase.Domain.Interfaces;
using BackBase.Infrastructure.Authentication;
using BackBase.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using DomainCharacter = BackBase.Domain.Entities.Character;

[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class CharacterRepositoryTests : IntegrationTestBase
{
    public CharacterRepositoryTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    private static readonly DateTime TestNow = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task AddAsync_PersistsCharacter()
    {
        // Arrange
        var (userId, _, _, _) = await RegisterAndLoginUserAsync();
        var character = DomainCharacter.Create("Aldric", CharacterClass.Warrior, userId, TestNow);

        // Act
        using (var addScope = Factory.Services.CreateScope())
        {
            var repository = addScope.ServiceProvider.GetRequiredService<ICharacterRepository>();
            await repository.AddAsync(character, CancellationToken.None);
        }

        // Assert -- read back in a fresh scope to ensure persistence (not just identity map)
        using var readScope = Factory.Services.CreateScope();
        var readRepository = readScope.ServiceProvider.GetRequiredService<ICharacterRepository>();
        var persisted = await readRepository.GetByUserIdAsync(userId, CancellationToken.None);

        Assert.NotNull(persisted);
        Assert.Equal(character.Id, persisted.Id);
        Assert.Equal(userId, persisted.UserId);
        Assert.Equal("Aldric", persisted.Name);
        Assert.Equal(DomainCharacter.NormalizeName("Aldric"), persisted.NormalizedName);
        Assert.Equal(CharacterClass.Warrior, persisted.Class);
        Assert.Equal(1, persisted.Level);
        Assert.Equal(0L, persisted.Xp);
        Assert.Equal(CharacterConstants.StarterGold, persisted.Gold);
        Assert.Equal(character.StrengthLevel, persisted.StrengthLevel);
        Assert.Equal(character.AgilityLevel, persisted.AgilityLevel);
        Assert.Equal(character.IntelligenceLevel, persisted.IntelligenceLevel);
        Assert.Equal(character.CritChanceLevel, persisted.CritChanceLevel);
        Assert.Equal(1, persisted.CritChanceLevel);
    }

    [Fact]
    public async Task AddAsync_DuplicateUserId_ThrowsConflictException()
    {
        // Arrange
        var (userId, _, _, _) = await RegisterAndLoginUserAsync();
        var first = DomainCharacter.Create(GenerateUniqueCharacterName("First"), CharacterClass.Warrior, userId, TestNow);
        var second = DomainCharacter.Create(GenerateUniqueCharacterName("Second"), CharacterClass.Mage, userId, TestNow);

        using var firstScope = Factory.Services.CreateScope();
        var firstRepository = firstScope.ServiceProvider.GetRequiredService<ICharacterRepository>();
        await firstRepository.AddAsync(first, CancellationToken.None);

        // Act + Assert
        using var secondScope = Factory.Services.CreateScope();
        var secondRepository = secondScope.ServiceProvider.GetRequiredService<ICharacterRepository>();
        var exception = await Assert.ThrowsAsync<ConflictException>(() =>
            secondRepository.AddAsync(second, CancellationToken.None));

        Assert.Equal(CharacterErrorMessages.UserAlreadyHasCharacter, exception.Message);
    }

    [Fact]
    public async Task AddAsync_DuplicateNormalizedName_ThrowsConflictException()
    {
        // Arrange -- two distinct users
        var (userOneId, _, _, _) = await RegisterAndLoginUserAsync();
        var (userTwoId, _, _, _) = await RegisterAndLoginUserAsync();

        var uniqueName = GenerateUniqueCharacterName("Hero");
        var firstCharacter = DomainCharacter.Create(uniqueName, CharacterClass.Warrior, userOneId, TestNow);
        var secondCharacter = DomainCharacter.Create(uniqueName.ToUpperInvariant(), CharacterClass.Ranger, userTwoId, TestNow);

        using var firstScope = Factory.Services.CreateScope();
        var firstRepository = firstScope.ServiceProvider.GetRequiredService<ICharacterRepository>();
        await firstRepository.AddAsync(firstCharacter, CancellationToken.None);

        // Act + Assert -- second name normalizes to the same value
        using var secondScope = Factory.Services.CreateScope();
        var secondRepository = secondScope.ServiceProvider.GetRequiredService<ICharacterRepository>();
        var exception = await Assert.ThrowsAsync<ConflictException>(() =>
            secondRepository.AddAsync(secondCharacter, CancellationToken.None));

        Assert.Equal(CharacterErrorMessages.NameAlreadyTaken, exception.Message);
    }

    [Fact]
    public async Task ExistsByUserIdAsync_ReturnsTrue_WhenCharacterExists()
    {
        // Arrange
        var (userId, _, _, _) = await RegisterAndLoginUserAsync();
        var character = DomainCharacter.Create(GenerateUniqueCharacterName("Exists"), CharacterClass.Warrior, userId, TestNow);

        using (var addScope = Factory.Services.CreateScope())
        {
            var addRepository = addScope.ServiceProvider.GetRequiredService<ICharacterRepository>();
            await addRepository.AddAsync(character, CancellationToken.None);
        }

        // Act
        using var scope = Factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<ICharacterRepository>();
        var exists = await repository.ExistsByUserIdAsync(userId, CancellationToken.None);

        // Assert
        Assert.True(exists);
    }

    [Fact]
    public async Task ExistsByUserIdAsync_ReturnsFalse_WhenNoCharacter()
    {
        // Arrange
        var (userId, _, _, _) = await RegisterAndLoginUserAsync();

        // Act
        using var scope = Factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<ICharacterRepository>();
        var exists = await repository.ExistsByUserIdAsync(userId, CancellationToken.None);

        // Assert
        Assert.False(exists);
    }

    [Fact]
    public async Task ExistsByNameAsync_ReturnsTrue_WhenNormalizedNameExists()
    {
        // Arrange
        var (userId, _, _, _) = await RegisterAndLoginUserAsync();
        var name = GenerateUniqueCharacterName("Gandalf");
        var character = DomainCharacter.Create(name, CharacterClass.Mage, userId, TestNow);

        using (var addScope = Factory.Services.CreateScope())
        {
            var addRepository = addScope.ServiceProvider.GetRequiredService<ICharacterRepository>();
            await addRepository.AddAsync(character, CancellationToken.None);
        }

        // Act -- pass a lower-cased name normalized via the entity helper
        using var scope = Factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<ICharacterRepository>();
        var exists = await repository.ExistsByNameAsync(
            DomainCharacter.NormalizeName(name.ToLowerInvariant()),
            CancellationToken.None);

        // Assert
        Assert.True(exists);
    }

    [Fact]
    public async Task ExistsByNameAsync_ReturnsFalse_WhenNormalizedNameDoesNotExist()
    {
        // Arrange -- no character created at all in this test's scope
        var nonExistentNormalized = DomainCharacter.NormalizeName(GenerateUniqueCharacterName("Ghost"));

        // Act
        using var scope = Factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<ICharacterRepository>();
        var exists = await repository.ExistsByNameAsync(nonExistentNormalized, CancellationToken.None);

        // Assert
        Assert.False(exists);
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsNull_WhenNotFound()
    {
        // Arrange
        var randomId = Guid.NewGuid();

        // Act
        using var scope = Factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<ICharacterRepository>();
        var result = await repository.GetByIdAsync(randomId, CancellationToken.None);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task GetByUserIdAsync_ReturnsNull_WhenNoCharacter()
    {
        // Arrange
        var (userId, _, _, _) = await RegisterAndLoginUserAsync();

        // Act
        using var scope = Factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<ICharacterRepository>();
        var result = await repository.GetByUserIdAsync(userId, CancellationToken.None);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task UpdateAsync_ConcurrentUpdate_ThrowsConflictException()
    {
        // Arrange -- seed a character
        var (userId, _, _, _) = await RegisterAndLoginUserAsync();
        var character = DomainCharacter.Create(GenerateUniqueCharacterName("Concur"), CharacterClass.Warrior, userId, TestNow);

        using (var seedScope = Factory.Services.CreateScope())
        {
            var seedRepository = seedScope.ServiceProvider.GetRequiredService<ICharacterRepository>();
            await seedRepository.AddAsync(character, CancellationToken.None);
        }

        // Act -- a sibling scope mutates the row, bumping xmin
        using (var siblingScope = Factory.Services.CreateScope())
        {
            var dbContext = siblingScope.ServiceProvider.GetRequiredService<AppDbContext>();
            var tracked = await dbContext.Characters.FirstAsync(c => c.UserId == userId);
            tracked.AddGold(10);
            await dbContext.SaveChangesAsync();
        }

        // Now a stale snapshot tries to update -- xmin no longer matches
        using var staleScope = Factory.Services.CreateScope();
        var staleDbContext = staleScope.ServiceProvider.GetRequiredService<AppDbContext>();
        var stale = await staleDbContext.Characters.FirstAsync(c => c.UserId == userId);

        // Simulate stale concurrency token by overwriting xmin shadow with the wrong value
        var entry = staleDbContext.Entry(stale);
        var currentXmin = (uint)entry.Property("xmin").CurrentValue!;
        entry.Property("xmin").OriginalValue = currentXmin - 1u;

        stale.AddGold(20);

        var repository = staleScope.ServiceProvider.GetRequiredService<ICharacterRepository>();
        var exception = await Assert.ThrowsAsync<ConflictException>(() =>
            repository.UpdateAsync(stale, CancellationToken.None));

        Assert.Equal(CharacterErrorMessages.CharacterUpdateConflict, exception.Message);
    }

    [Fact]
    public async Task CascadeDelete_RemovesCharacter_WhenUserDeleted()
    {
        // Arrange -- create user + character
        var (userId, _, _, _) = await RegisterAndLoginUserAsync();
        var character = DomainCharacter.Create(GenerateUniqueCharacterName("Cascade"), CharacterClass.Ranger, userId, TestNow);

        using (var addScope = Factory.Services.CreateScope())
        {
            var addRepository = addScope.ServiceProvider.GetRequiredService<ICharacterRepository>();
            await addRepository.AddAsync(character, CancellationToken.None);
        }

        // Act -- delete the user via UserManager (cascade FK should remove the character)
        using (var deleteScope = Factory.Services.CreateScope())
        {
            var userManager = deleteScope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = await userManager.FindByIdAsync(userId.ToString());
            Assert.NotNull(user);
            var deleteResult = await userManager.DeleteAsync(user);
            Assert.True(deleteResult.Succeeded);
        }

        // Assert -- character gone (verified via raw context for absolute certainty)
        using var verifyScope = Factory.Services.CreateScope();
        var dbContext = verifyScope.ServiceProvider.GetRequiredService<AppDbContext>();
        var stillThere = await dbContext.Characters
            .AsNoTracking()
            .AnyAsync(c => c.Id == character.Id, CancellationToken.None);

        Assert.False(stillThere);
    }

    private static string GenerateUniqueCharacterName(string prefix)
    {
        // Name max length is 16 -- keep prefix short and append 8 hex chars (total <= 16)
        var trimmedPrefix = prefix.Length > 7 ? prefix[..7] : prefix;
        return $"{trimmedPrefix}{Guid.NewGuid().ToString("N")[..8]}";
    }
}
