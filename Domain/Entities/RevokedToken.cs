using BackBase.Domain.Common;
using BackBase.Domain.Constants;

namespace BackBase.Domain.Entities;

public sealed class RevokedToken : Entity
{
    public string Jti { get; private set; }
    public Guid UserId { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public DateTime RevokedAt { get; private set; }

    private RevokedToken()
    {
        Jti = string.Empty;
    }

    public static RevokedToken Create(string jti, Guid userId, DateTime expiresAt, DateTime revokedAt)
    {
        if (string.IsNullOrWhiteSpace(jti))
            throw new DomainException(RevokedTokenDomainErrors.JtiRequired);

        if (userId == Guid.Empty)
            throw new DomainException(RevokedTokenDomainErrors.UserIdRequired);

        return new RevokedToken
        {
            Id = Guid.NewGuid(),
            Jti = jti,
            UserId = userId,
            ExpiresAt = expiresAt,
            RevokedAt = revokedAt
        };
    }
}
