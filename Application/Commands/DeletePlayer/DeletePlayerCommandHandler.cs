namespace BackBase.Application.Commands.DeletePlayer;

using BackBase.Application.Authorization;
using BackBase.Application.Constants;
using BackBase.Application.Enums;
using BackBase.Application.Exceptions;
using BackBase.Application.Interfaces;
using MediatR;

public sealed class DeletePlayerCommandHandler : IRequestHandler<DeletePlayerCommand>
{
    private readonly IIdentityService _identityService;

    public DeletePlayerCommandHandler(IIdentityService identityService)
    {
        _identityService = identityService;
    }

    public async Task Handle(DeletePlayerCommand request, CancellationToken cancellationToken)
    {
        if (request.CallerUserId == request.TargetUserId)
            throw new ForbiddenException(AuthErrorMessages.CannotDeleteOwnAccount);

        var targetUser = await _identityService.FindByIdAsync(request.TargetUserId, cancellationToken).ConfigureAwait(false);

        if (targetUser is null)
            throw new NotFoundException(AuthErrorMessages.UserNotFound);

        var callerLevel = await GetHighestRoleLevelAsync(request.CallerUserId, cancellationToken).ConfigureAwait(false);
        var targetLevel = await GetHighestRoleLevelAsync(request.TargetUserId, cancellationToken).ConfigureAwait(false);

        if (callerLevel <= targetLevel)
            throw new ForbiddenException(AuthErrorMessages.InsufficientRoleLevel);

        await _identityService.HardDeleteAsync(request.TargetUserId, cancellationToken).ConfigureAwait(false);
    }

    private async Task<RoleLevel> GetHighestRoleLevelAsync(Guid userId, CancellationToken cancellationToken)
    {
        var roles = await _identityService.GetRolesAsync(userId, cancellationToken).ConfigureAwait(false);
        return RoleHierarchy.GetHighestLevel(roles);
    }
}
