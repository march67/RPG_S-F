namespace BackBase.API.IntegrationTests.Infrastructure;

using BackBase.API.IntegrationTests.Fixtures;
using BackBase.Domain.Enums;
using BackBase.Infrastructure.Data;
using BackBase.Infrastructure.Data.Interceptors;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using DomainCharacter = BackBase.Domain.Entities.Character;

[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class AuditableEntityInterceptorTests : IntegrationTestBase
{
    private static readonly DateTime CreationTime = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    public AuditableEntityInterceptorTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task SaveChanges_ModifiedAuditable_StampsUpdatedAtFromTimeProvider()
    {
        // Arrange -- own user (FK target) and an interceptor-enabled context pinned to a fake clock.
        var (userId, _, _, _) = await RegisterAndLoginUserAsync();
        var connectionString = GetConnectionString();
        var fakeTime = new FakeTimeProvider(new DateTimeOffset(CreationTime));

        Guid characterId;
        DateTime originalCreatedAt;
        DateTime insertedUpdatedAt;

        await using (var seedContext = CreateContextWith(fakeTime, connectionString))
        {
            var character = DomainCharacter.Create("Auditable", CharacterClass.Warrior, userId, CreationTime);
            characterId = character.Id;
            originalCreatedAt = character.CreatedAt;
            insertedUpdatedAt = character.UpdatedAt;
            seedContext.Characters.Add(character);
            await seedContext.SaveChangesAsync();
        }

        // Act -- advance the clock, mutate the row, persist (interceptor fires on Modified state).
        var mutationTime = CreationTime.AddHours(5);
        fakeTime.SetUtcNow(new DateTimeOffset(mutationTime));

        await using (var mutateContext = CreateContextWith(fakeTime, connectionString))
        {
            var tracked = await mutateContext.Characters.SingleAsync(c => c.Id == characterId);
            tracked.AddGold(100);
            await mutateContext.SaveChangesAsync();
        }

        // Assert -- UpdatedAt jumps to the fake clock; CreatedAt stays frozen at insertion.
        await using var verifyContext = CreateContextWith(fakeTime, connectionString);
        var persisted = await verifyContext.Characters.AsNoTracking().SingleAsync(c => c.Id == characterId);

        Assert.Equal(CreationTime, insertedUpdatedAt);
        Assert.Equal(mutationTime, persisted.UpdatedAt);
        Assert.Equal(originalCreatedAt, persisted.CreatedAt);
        Assert.NotEqual(persisted.CreatedAt, persisted.UpdatedAt);
    }

    [Fact]
    public async Task SaveChanges_NoMutation_DoesNotBumpUpdatedAt()
    {
        // Arrange
        var (userId, _, _, _) = await RegisterAndLoginUserAsync();
        var connectionString = GetConnectionString();
        var fakeTime = new FakeTimeProvider(new DateTimeOffset(CreationTime));

        Guid characterId;
        await using (var seedContext = CreateContextWith(fakeTime, connectionString))
        {
            var character = DomainCharacter.Create("NoOpHero", CharacterClass.Mage, userId, CreationTime);
            characterId = character.Id;
            seedContext.Characters.Add(character);
            await seedContext.SaveChangesAsync();
        }

        // Act -- load then SaveChanges without touching any field; entity stays Unchanged.
        fakeTime.SetUtcNow(new DateTimeOffset(CreationTime.AddHours(10)));
        await using (var noOpContext = CreateContextWith(fakeTime, connectionString))
        {
            _ = await noOpContext.Characters.SingleAsync(c => c.Id == characterId);
            await noOpContext.SaveChangesAsync();
        }

        // Assert -- UpdatedAt unchanged because the interceptor only stamps Modified entries.
        await using var verifyContext = CreateContextWith(fakeTime, connectionString);
        var persisted = await verifyContext.Characters.AsNoTracking().SingleAsync(c => c.Id == characterId);

        Assert.Equal(CreationTime, persisted.UpdatedAt);
    }

    private AppDbContext CreateContextWith(TimeProvider timeProvider, string connectionString)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connectionString)
            .AddInterceptors(new AuditableEntityInterceptor(timeProvider))
            .Options;
        return new AppDbContext(options);
    }

    private string GetConnectionString()
    {
        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return dbContext.Database.GetConnectionString()!;
    }
}
