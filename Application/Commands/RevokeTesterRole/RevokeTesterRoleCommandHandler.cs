namespace BackBase.Application.Commands.RevokeTesterRole;

using BackBase.Application.Constants;
using BackBase.Application.Exceptions;
using BackBase.Application.Interfaces;
using MediatR;

public sealed class RevokeTesterRoleCommandHandler : IRequestHandler<RevokeTesterRoleCommand>
{
    private readonly IIdentityService _identityService;

    public RevokeTesterRoleCommandHandler(IIdentityService identityService)
    {
        _identityService = identityService;
    }

    public async Task Handle(RevokeTesterRoleCommand request, CancellationToken cancellationToken)
    {
        if (request.CallerUserId == request.TargetUserId)
            throw new ForbiddenException(AuthErrorMessages.CannotChangeOwnRole);

        var user = await _identityService.FindByIdAsync(request.TargetUserId, cancellationToken).ConfigureAwait(false);
        if (user is null)
            throw new NotFoundException(AuthErrorMessages.UserNotFound);

        var roles = await _identityService.GetRolesAsync(request.TargetUserId, cancellationToken).ConfigureAwait(false);
        if (!roles.Any(r => string.Equals(r, AppRoles.Tester, StringComparison.Ordinal)))
            return;

        await _identityService.RemoveRoleAsync(request.TargetUserId, AppRoles.Tester, cancellationToken).ConfigureAwait(false);
    }
}
