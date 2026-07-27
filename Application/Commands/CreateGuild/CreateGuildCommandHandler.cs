namespace BackBase.Application.Commands.CreateGuild;

using BackBase.Application.Constants;
using BackBase.Application.DTOs.Output;
using BackBase.Application.Exceptions;
using BackBase.Domain.Entities;
using BackBase.Domain.Interfaces;
using MediatR;

public sealed class CreateGuildCommandHandler : IRequestHandler<CreateGuildCommand, GuildOutput>
{
    private readonly IGuildRepository _repository;

    public CreateGuildCommandHandler(IGuildRepository repository)
    {
        _repository = repository;
    }

    public async Task<GuildOutput> Handle(CreateGuildCommand request, CancellationToken cancellationToken)
    {
        if (await _repository.IsUserInAnyGuildAsync(request.FounderUserId, cancellationToken).ConfigureAwait(false))
            throw new ConflictException(GuildErrorMessages.UserAlreadyInGuild);

        var normalized = Guild.NormalizeName(request.Name);
        if (await _repository.ExistsByNormalizedNameAsync(normalized, cancellationToken).ConfigureAwait(false))
            throw new ConflictException(GuildErrorMessages.NameAlreadyTaken);

        var guild = Guild.Create(request.Name, request.Description, request.FounderUserId, DateTime.UtcNow);

        await _repository.AddAsync(guild, cancellationToken).ConfigureAwait(false);

        return GuildOutput.FromEntity(guild);
    }
}
