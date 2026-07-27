namespace BackBase.Application.Commands.RefreshToken;

using BackBase.Application.Constants;
using BackBase.Application.DTOs.Output;
using BackBase.Application.Exceptions;
using BackBase.Application.Interfaces;
using BackBase.Domain.Entities;
using BackBase.Domain.Interfaces;
using MediatR;

public sealed class RefreshTokenCommandHandler : IRequestHandler<RefreshTokenCommand, AuthTokenResult>
{
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IRevokedTokenRepository _revokedTokenRepository;
    private readonly IIdentityService _identityService;

    public RefreshTokenCommandHandler(
        IJwtTokenService jwtTokenService,
        IRevokedTokenRepository revokedTokenRepository,
        IIdentityService identityService)
    {
        _jwtTokenService = jwtTokenService;
        _revokedTokenRepository = revokedTokenRepository;
        _identityService = identityService;
    }

    public async Task<AuthTokenResult> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
    {
        var tokenInfo = _jwtTokenService.ValidateAndExtractRefreshTokenInfo(request.RefreshToken);
        if (tokenInfo is null)
            throw new AuthenticationException(AuthErrorMessages.InvalidRefreshToken);

        if (await _revokedTokenRepository.IsRevokedAsync(tokenInfo.Jti, cancellationToken).ConfigureAwait(false))
            throw new AuthenticationException(AuthErrorMessages.RefreshTokenRevoked);

        var user = await _identityService.FindByIdAsync(tokenInfo.UserId, cancellationToken).ConfigureAwait(false);
        if (user is null)
            throw new AuthenticationException(AuthErrorMessages.InvalidRefreshToken);

        if (await _identityService.IsBannedAsync(user.UserId, cancellationToken).ConfigureAwait(false))
            throw new AuthenticationException(AuthErrorMessages.UserAccountBanned);

        if (await _identityService.IsDeactivatedAsync(user.UserId, cancellationToken).ConfigureAwait(false))
            throw new AuthenticationException(AuthErrorMessages.AccountDeactivated);

        var roles = await _identityService.GetRolesAsync(user.UserId, cancellationToken).ConfigureAwait(false);

        var (accessToken, accessExpiresAt) = _jwtTokenService.GenerateAccessToken(user.UserId, user.Email, roles);
        var (refreshToken, _) = _jwtTokenService.GenerateRefreshToken(user.UserId, user.Email);

        var revokedToken = RevokedToken.Create(tokenInfo.Jti, tokenInfo.UserId, tokenInfo.ExpiresAt, DateTime.UtcNow);
        await _revokedTokenRepository.RevokeAsync(revokedToken, cancellationToken).ConfigureAwait(false);

        return new AuthTokenResult(accessToken, refreshToken, accessExpiresAt);
    }
}
