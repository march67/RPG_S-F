namespace BackBase.Infrastructure.Authentication;

using BackBase.Application.Constants;
using BackBase.Application.Exceptions;
using Microsoft.AspNetCore.Identity;

public sealed class ApplicationUser : IdentityUser<Guid>
{
    public DateTime? BannedUntil { get; private set; }

    public string? AvatarUrl { get; private set; }

    public DateTime? DeactivatedAt { get; private set; }

    public bool IsDeactivated => DeactivatedAt.HasValue;

    public void UpdateAvatar(string? avatarUrl) => AvatarUrl = avatarUrl;

    public void Deactivate()
    {
        if (IsDeactivated)
            throw new ConflictException(AuthErrorMessages.AccountAlreadyDeactivated);

        DeactivatedAt = DateTime.UtcNow;
    }

    public void Reactivate()
    {
        if (!IsDeactivated)
            throw new ConflictException(AuthErrorMessages.AccountNotDeactivated);

        DeactivatedAt = null;
    }
}
