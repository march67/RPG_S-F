namespace BackBase.Application.Queries.GetMyProfile;

using BackBase.Application.DTOs.Output;
using BackBase.Application.Interfaces;
using MediatR;

public sealed class GetMyProfileQueryHandler : IRequestHandler<GetMyProfileQuery, UserAccountInfo>
{
    private readonly IIdentityService _identityService;

    public GetMyProfileQueryHandler(IIdentityService identityService)
    {
        _identityService = identityService;
    }

    public async Task<UserAccountInfo> Handle(GetMyProfileQuery request, CancellationToken cancellationToken)
    {
        return await _identityService.GetAccountInfoAsync(request.UserId, cancellationToken).ConfigureAwait(false);
    }
}
