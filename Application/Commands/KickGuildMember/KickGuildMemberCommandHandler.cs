namespace BackBase.Application.Commands.KickGuildMember;

using BackBase.Application.Constants;
using BackBase.Application.Exceptions;
using BackBase.Domain.Interfaces;
using MediatR;

public sealed class KickGuildMemberCommandHandler : IRequestHandler<KickGuildMemberCommand>
{
    private readonly IGuildRepository _guildRepository;
    private readonly IUnitOfWork _unitOfWork;

    public KickGuildMemberCommandHandler(IGuildRepository guildRepository, IUnitOfWork unitOfWork)
    {
        _guildRepository = guildRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(KickGuildMemberCommand request, CancellationToken cancellationToken)
    {
        var guild = await _guildRepository.GetByIdWithMembersAsync(request.GuildId, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException(GuildErrorMessages.GuildNotFound);

        if (!guild.HasMember(request.TargetUserId))
            throw new NotFoundException(GuildErrorMessages.MemberNotInGuild);

        guild.RemoveMember(request.CallerUserId, request.TargetUserId);

        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }
}
