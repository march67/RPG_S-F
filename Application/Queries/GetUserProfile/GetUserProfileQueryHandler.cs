namespace BackBase.Application.Queries.GetUserProfile;

using BackBase.Application.Constants;
using BackBase.Application.DTOs.Output;
using BackBase.Application.Exceptions;
using BackBase.Application.Interfaces;
using MediatR;

public sealed class GetUserProfileQueryHandler : IRequestHandler<GetUserProfileQuery, UserAccountInfo>
{
    private readonly IIdentityService _identityService;

    public GetUserProfileQueryHandler(IIdentityService identityService)
    {
        _identityService = identityService;
    }

    public async Task<UserAccountInfo> Handle(GetUserProfileQuery request, CancellationToken cancellationToken)
    {
        if (!request.IsAdmin && request.TargetUserId != request.RequestingUserId)
            throw new ForbiddenException(AuthErrorMessages.AccountAccessForbidden);

        return await _identityService.GetAccountInfoAsync(request.TargetUserId, cancellationToken).ConfigureAwait(false);
    }
}
