namespace BackBase.API.IntegrationTests.Auth;

using BackBase.API.IntegrationTests.Fixtures;
using BackBase.Domain.Entities;
using BackBase.Domain.Interfaces;
using BackBase.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class RevokedTokenPersistenceTests : IntegrationTestBase
{
    public RevokedTokenPersistenceTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task RevokeAsync_PersistsAndReloadsInheritedId()
    {
        // Arrange
        var jti = Guid.NewGuid().ToString();
        var userId = Guid.NewGuid();
        var expiresAt = DateTime.UtcNow.AddHours(1);
        var token = RevokedToken.Create(jti, userId, expiresAt, DateTime.UtcNow);
        var expectedId = token.Id;

        // Act -- persist in one scope
        using (var writeScope = Factory.Services.CreateScope())
        {
            var repository = writeScope.ServiceProvider.GetRequiredService<IRevokedTokenRepository>();
            await repository.RevokeAsync(token, CancellationToken.None);
        }

        // Assert -- reload from a fresh scope (no identity-map reuse)
        using var readScope = Factory.Services.CreateScope();
        var dbContext = readScope.ServiceProvider.GetRequiredService<AppDbContext>();
        var reloaded = await dbContext.RevokedTokens
            .AsNoTracking()
            .SingleAsync(t => t.Jti == jti);

        Assert.NotEqual(Guid.Empty, reloaded.Id);
        Assert.Equal(expectedId, reloaded.Id);
        Assert.Equal(jti, reloaded.Jti);
        Assert.Equal(userId, reloaded.UserId);

        // Entity identity equality holds across the reload (same type, same Id).
        Assert.True(token.Equals(reloaded));
        Assert.True(token == reloaded);
    }

    [Fact]
    public async Task IsRevokedAsync_AfterRevoke_ReturnsTrue()
    {
        // Arrange
        var jti = Guid.NewGuid().ToString();
        var token = RevokedToken.Create(jti, Guid.NewGuid(), DateTime.UtcNow.AddHours(1), DateTime.UtcNow);

        // Act
        using (var writeScope = Factory.Services.CreateScope())
        {
            var repository = writeScope.ServiceProvider.GetRequiredService<IRevokedTokenRepository>();
            await repository.RevokeAsync(token, CancellationToken.None);
        }

        // Assert
        using var readScope = Factory.Services.CreateScope();
        var readRepository = readScope.ServiceProvider.GetRequiredService<IRevokedTokenRepository>();
        var isRevoked = await readRepository.IsRevokedAsync(jti, CancellationToken.None);

        Assert.True(isRevoked);
    }
}
