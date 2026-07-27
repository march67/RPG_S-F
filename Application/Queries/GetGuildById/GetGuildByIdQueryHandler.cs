namespace BackBase.Application.Queries.GetGuildById;

using BackBase.Application.Constants;
using BackBase.Application.DTOs.Output;
using BackBase.Application.Exceptions;
using BackBase.Domain.Interfaces;
using MediatR;

public sealed class GetGuildByIdQueryHandler : IRequestHandler<GetGuildByIdQuery, GuildOutput>
{
    private readonly IGuildRepository _repository;

    public GetGuildByIdQueryHandler(IGuildRepository repository)
    {
        _repository = repository;
    }

    public async Task<GuildOutput> Handle(GetGuildByIdQuery request, CancellationToken cancellationToken)
    {
        var guild = await _repository.GetByIdWithMembersAsync(request.Id, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException(GuildErrorMessages.GuildNotFound);

        return GuildOutput.FromEntity(guild);
    }
}
