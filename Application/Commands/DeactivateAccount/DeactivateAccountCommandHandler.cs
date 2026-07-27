namespace BackBase.Application.Commands.DeactivateAccount;

using BackBase.Application.Interfaces;
using MediatR;

public sealed class DeactivateAccountCommandHandler : IRequestHandler<DeactivateAccountCommand>
{
    private readonly IIdentityService _identityService;

    public DeactivateAccountCommandHandler(IIdentityService identityService)
    {
        _identityService = identityService;
    }

    public async Task Handle(DeactivateAccountCommand request, CancellationToken cancellationToken)
    {
        await _identityService.DeactivateAsync(request.UserId, cancellationToken).ConfigureAwait(false);
    }
}
