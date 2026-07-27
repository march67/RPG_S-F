namespace BackBase.Application.Queries.CheckCharacterNameAvailability;

using BackBase.Application.DTOs.Output;
using BackBase.Domain.Entities;
using BackBase.Domain.Interfaces;
using MediatR;

public sealed class CheckCharacterNameAvailabilityQueryHandler
    : IRequestHandler<CheckCharacterNameAvailabilityQuery, CharacterNameAvailabilityOutput>
{
    private readonly ICharacterRepository _repository;

    public CheckCharacterNameAvailabilityQueryHandler(ICharacterRepository repository)
    {
        _repository = repository;
    }

    public async Task<CharacterNameAvailabilityOutput> Handle(
        CheckCharacterNameAvailabilityQuery request, CancellationToken cancellationToken)
    {
        var trimmed = request.Name.Trim();
        var normalized = Character.NormalizeName(request.Name);

        var exists = await _repository.ExistsByNameAsync(normalized, cancellationToken).ConfigureAwait(false);

        return new CharacterNameAvailabilityOutput(trimmed, !exists);
    }
}
