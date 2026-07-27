namespace BackBase.Application.Commands.LeaveGuild;

using BackBase.Application.Constants;
using BackBase.Application.Exceptions;
using BackBase.Domain.Enums;
using BackBase.Domain.Interfaces;
using MediatR;

public sealed class LeaveGuildCommandHandler : IRequestHandler<LeaveGuildCommand>
{
    private readonly IGuildRepository _guildRepository;
    private readonly IUnitOfWork _unitOfWork;

    public LeaveGuildCommandHandler(IGuildRepository guildRepository, IUnitOfWork unitOfWork)
    {
        _guildRepository = guildRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(LeaveGuildCommand request, CancellationToken cancellationToken)
    {
        var guild = await _guildRepository.GetByIdWithMembersAsync(request.GuildId, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException(GuildErrorMessages.GuildNotFound);

        if (!guild.HasMember(request.CallerUserId))
            throw new NotFoundException(GuildErrorMessages.NotAMember);

        var outcome = guild.Leave(request.CallerUserId);
        if (outcome == GuildLeaveOutcome.Disbanded)
            _guildRepository.Remove(guild);

        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }
}
