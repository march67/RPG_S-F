namespace BackBase.Application.Queries.GetMyCharacter;

using BackBase.Application.Constants;
using BackBase.Application.DTOs.Output;
using BackBase.Application.Exceptions;
using BackBase.Domain.Interfaces;
using MediatR;

public sealed class GetMyCharacterQueryHandler : IRequestHandler<GetMyCharacterQuery, CharacterOutput>
{
    private readonly ICharacterRepository _repository;

    public GetMyCharacterQueryHandler(ICharacterRepository repository)
    {
        _repository = repository;
    }

    public async Task<CharacterOutput> Handle(GetMyCharacterQuery request, CancellationToken cancellationToken)
    {
        var utcNow = DateTime.UtcNow;

        var character = await _repository.GetByUserIdWithItemsAsync(request.UserId, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException(CharacterErrorMessages.CharacterNotFound);

        return CharacterOutput.FromEntity(character, utcNow);
    }
}
