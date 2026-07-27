namespace BackBase.Application.Commands.ReactivateAccount;

using BackBase.Application.Interfaces;
using MediatR;

public sealed class ReactivateAccountCommandHandler : IRequestHandler<ReactivateAccountCommand>
{
    private readonly IIdentityService _identityService;

    public ReactivateAccountCommandHandler(IIdentityService identityService)
    {
        _identityService = identityService;
    }

    public async Task Handle(ReactivateAccountCommand request, CancellationToken cancellationToken)
    {
        await _identityService.ReactivateAsync(request.TargetUserId, cancellationToken).ConfigureAwait(false);
    }
}
