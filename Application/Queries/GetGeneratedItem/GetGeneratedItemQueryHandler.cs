using BackBase.Application.Constants;
using BackBase.Application.DTOs.Output;
using BackBase.Application.Exceptions;
using BackBase.Domain.Interfaces;
using BackBase.Domain.Services;
using MediatR;

namespace BackBase.Application.Queries.GetGeneratedItem;

public sealed class GetGeneratedItemQueryHandler : IRequestHandler<GetGeneratedItemQuery, GeneratedItemOutput>
{
    private readonly ICharacterRepository _repository;
    private readonly IRandomSource _rng;

    public GetGeneratedItemQueryHandler(ICharacterRepository repository, IRandomSource rng)
    {
        _repository = repository;
        _rng = rng;
    }

    public async Task<GeneratedItemOutput> Handle(
        GetGeneratedItemQuery request,
        CancellationToken cancellationToken)
    {
        int level;
        if (request.Level.HasValue)
        {
            level = request.Level.Value;
        }
        else
        {
            var character = await _repository.GetByUserIdAsync(request.UserId, cancellationToken).ConfigureAwait(false)
                ?? throw new NotFoundException(CharacterErrorMessages.CharacterNotFound);
            level = character.Level;
        }

        var item = ItemGenerator.Generate(level, request.CharacterClass, request.Rarity, request.Slot, _rng);
        return GeneratedItemOutput.FromGenerated(item);
    }
}
