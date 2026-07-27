namespace BackBase.Application.Queries.GetMyGuild;

using BackBase.Application.Constants;
using BackBase.Application.DTOs.Output;
using BackBase.Application.Exceptions;
using BackBase.Domain.Interfaces;
using MediatR;

public sealed class GetMyGuildQueryHandler : IRequestHandler<GetMyGuildQuery, GuildOutput>
{
    private readonly IGuildRepository _repository;

    public GetMyGuildQueryHandler(IGuildRepository repository)
    {
        _repository = repository;
    }

    public async Task<GuildOutput> Handle(GetMyGuildQuery request, CancellationToken cancellationToken)
    {
        var guild = await _repository.GetByUserIdWithMembersAsync(request.UserId, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException(GuildErrorMessages.GuildNotFound);

        return GuildOutput.FromEntity(guild);
    }
}
