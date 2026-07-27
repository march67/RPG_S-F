namespace BackBase.Application.Commands.UpdateProfile;

using BackBase.Application.DTOs.Output;
using BackBase.Application.Interfaces;
using MediatR;

public sealed class UpdateProfileCommandHandler : IRequestHandler<UpdateProfileCommand, UserAccountInfo>
{
    private readonly IIdentityService _identityService;

    public UpdateProfileCommandHandler(IIdentityService identityService)
    {
        _identityService = identityService;
    }

    public async Task<UserAccountInfo> Handle(UpdateProfileCommand request, CancellationToken cancellationToken)
    {
        await _identityService.UpdateAvatarAsync(request.UserId, request.AvatarUrl, cancellationToken).ConfigureAwait(false);

        return await _identityService.GetAccountInfoAsync(request.UserId, cancellationToken).ConfigureAwait(false);
    }
}
