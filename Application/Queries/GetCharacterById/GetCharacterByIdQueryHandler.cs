namespace BackBase.Application.Queries.GetCharacterById;

using BackBase.Application.Constants;
using BackBase.Application.DTOs.Output;
using BackBase.Application.Exceptions;
using BackBase.Domain.Interfaces;
using MediatR;

public sealed class GetCharacterByIdQueryHandler : IRequestHandler<GetCharacterByIdQuery, CharacterOutput>
{
    private readonly ICharacterRepository _repository;

    public GetCharacterByIdQueryHandler(ICharacterRepository repository)
    {
        _repository = repository;
    }

    public async Task<CharacterOutput> Handle(GetCharacterByIdQuery request, CancellationToken cancellationToken)
    {
        var utcNow = DateTime.UtcNow;

        var character = await _repository.GetByIdWithItemsAsync(request.Id, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException(CharacterErrorMessages.CharacterNotFound);

        if (character.UserId != request.RequestingUserId)
            throw new ForbiddenException(CharacterErrorMessages.CharacterAccessForbidden);

        return CharacterOutput.FromEntity(character, utcNow);
    }
}
