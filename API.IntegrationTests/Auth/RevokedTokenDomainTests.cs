namespace BackBase.API.IntegrationTests.Auth;

using BackBase.Domain.Common;
using BackBase.Domain.Constants;
using BackBase.Domain.Entities;

public sealed class RevokedTokenDomainTests
{
    private const string SampleJti = "f47ac10b-58cc-4372-a567-0e02b2c3d479";
    private static readonly Guid SampleUserId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly DateTime SampleExpiresAt = new(2030, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime SampleRevokedAt = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    // ----- RevokedToken.Create -- happy paths -----

    [Fact]
    public void Create_ValidInput_ReturnsInstanceWithAllFields()
    {
        var revokedAt = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

        var token = RevokedToken.Create(SampleJti, SampleUserId, SampleExpiresAt, revokedAt);

        Assert.NotEqual(Guid.Empty, token.Id);
        Assert.Equal(SampleJti, token.Jti);
        Assert.Equal(SampleUserId, token.UserId);
        Assert.Equal(SampleExpiresAt, token.ExpiresAt);
        Assert.Equal(revokedAt, token.RevokedAt);
    }

    [Fact]
    public void Create_SetsRevokedAtToProvidedValue()
    {
        var token = RevokedToken.Create(SampleJti, SampleUserId, SampleExpiresAt, SampleRevokedAt);

        Assert.Equal(SampleRevokedAt, token.RevokedAt);
    }

    [Fact]
    public void Create_IsEntityWithNonEmptyId()
    {
        var token = RevokedToken.Create(SampleJti, SampleUserId, SampleExpiresAt, SampleRevokedAt);

        Assert.IsAssignableFrom<Entity>(token);
        Assert.NotEqual(Guid.Empty, token.Id);
    }

    [Fact]
    public void Create_TwoTokens_HaveDistinctIdsAndAreNotEqual()
    {
        var first = RevokedToken.Create(SampleJti, SampleUserId, SampleExpiresAt, SampleRevokedAt);
        var second = RevokedToken.Create(SampleJti, SampleUserId, SampleExpiresAt, SampleRevokedAt);

        Assert.NotEqual(first.Id, second.Id);
        Assert.False(first.Equals(second));
        Assert.True(first != second);
    }

    // ----- RevokedToken.Create -- jti invariants -----

    [Fact]
    public void Create_JtiNull_ThrowsDomainException()
    {
        var ex = Assert.Throws<DomainException>(() =>
            RevokedToken.Create(null!, SampleUserId, SampleExpiresAt, SampleRevokedAt));
        Assert.Equal(RevokedTokenDomainErrors.JtiRequired, ex.Message);
    }

    [Fact]
    public void Create_JtiEmpty_ThrowsDomainException()
    {
        var ex = Assert.Throws<DomainException>(() =>
            RevokedToken.Create(string.Empty, SampleUserId, SampleExpiresAt, SampleRevokedAt));
        Assert.Equal(RevokedTokenDomainErrors.JtiRequired, ex.Message);
    }

    [Fact]
    public void Create_JtiWhitespace_ThrowsDomainException()
    {
        var ex = Assert.Throws<DomainException>(() =>
            RevokedToken.Create("   ", SampleUserId, SampleExpiresAt, SampleRevokedAt));
        Assert.Equal(RevokedTokenDomainErrors.JtiRequired, ex.Message);
    }

    // ----- RevokedToken.Create -- userId invariant -----

    [Fact]
    public void Create_UserIdEmpty_ThrowsDomainException()
    {
        var ex = Assert.Throws<DomainException>(() =>
            RevokedToken.Create(SampleJti, Guid.Empty, SampleExpiresAt, SampleRevokedAt));
        Assert.Equal(RevokedTokenDomainErrors.UserIdRequired, ex.Message);
    }
}
