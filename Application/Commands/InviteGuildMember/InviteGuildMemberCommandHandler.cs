namespace BackBase.Application.Commands.InviteGuildMember;

using BackBase.Application.Constants;
using BackBase.Application.DTOs.Output;
using BackBase.Application.Exceptions;
using BackBase.Domain.Entities;
using BackBase.Domain.Interfaces;
using MediatR;

public sealed class InviteGuildMemberCommandHandler : IRequestHandler<InviteGuildMemberCommand, GuildMemberOutput>
{
    private readonly IGuildRepository _guildRepository;
    private readonly ICharacterRepository _characterRepository;
    private readonly IUnitOfWork _unitOfWork;

    public InviteGuildMemberCommandHandler(
        IGuildRepository guildRepository,
        ICharacterRepository characterRepository,
        IUnitOfWork unitOfWork)
    {
        _guildRepository = guildRepository;
        _characterRepository = characterRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<GuildMemberOutput> Handle(InviteGuildMemberCommand request, CancellationToken cancellationToken)
    {
        var guild = await _guildRepository.GetByIdWithMembersAsync(request.GuildId, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException(GuildErrorMessages.GuildNotFound);

        guild.EnsureIsChief(request.CallerUserId);

        var normalizedName = Character.NormalizeName(request.Pseudo);
        var targetUserId = await _characterRepository
            .GetUserIdByNormalizedNameAsync(normalizedName, cancellationToken)
            .ConfigureAwait(false);
        if (targetUserId is null)
            throw new NotFoundException(GuildErrorMessages.TargetUserNotFound);

        var isAlreadyInGuild = await _guildRepository
            .IsUserInAnyGuildAsync(targetUserId.Value, cancellationToken)
            .ConfigureAwait(false);
        if (isAlreadyInGuild)
            throw new ConflictException(GuildErrorMessages.TargetUserAlreadyInGuild);

        var membership = guild.AddMember(request.CallerUserId, targetUserId.Value, DateTime.UtcNow);

        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return GuildMemberOutput.FromEntity(membership);
    }
}
