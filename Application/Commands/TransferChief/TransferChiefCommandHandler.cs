namespace BackBase.Application.Commands.TransferChief;

using BackBase.Application.Constants;
using BackBase.Application.Exceptions;
using BackBase.Domain.Interfaces;
using MediatR;

public sealed class TransferChiefCommandHandler : IRequestHandler<TransferChiefCommand>
{
    private readonly IGuildRepository _guildRepository;
    private readonly IUnitOfWork _unitOfWork;

    public TransferChiefCommandHandler(IGuildRepository guildRepository, IUnitOfWork unitOfWork)
    {
        _guildRepository = guildRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(TransferChiefCommand request, CancellationToken cancellationToken)
    {
        var guild = await _guildRepository.GetByIdWithMembersAsync(request.GuildId, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException(GuildErrorMessages.GuildNotFound);

        if (!guild.HasMember(request.NewChiefUserId))
            throw new NotFoundException(GuildErrorMessages.NewChiefNotInGuild);

        guild.TransferChief(request.CallerUserId, request.NewChiefUserId);

        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }
}
