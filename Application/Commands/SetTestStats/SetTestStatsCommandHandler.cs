using BackBase.Application.Constants;
using BackBase.Application.DTOs.Output;
using BackBase.Application.Exceptions;
using BackBase.Domain.Interfaces;
using MediatR;

namespace BackBase.Application.Commands.SetTestStats;

public sealed class SetTestStatsCommandHandler
    : IRequestHandler<SetTestStatsCommand, CharacterOutput>
{
    private readonly ICharacterRepository _characterRepository;

    public SetTestStatsCommandHandler(ICharacterRepository characterRepository)
    {
        _characterRepository = characterRepository;
    }

    public async Task<CharacterOutput> Handle(SetTestStatsCommand request, CancellationToken cancellationToken)
    {
        var character = await _characterRepository
            .GetByUserIdWithItemsAsync(request.UserId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException(CharacterErrorMessages.CharacterNotFound);

        character.SetAttributeLevels(request.Strength, request.Agility, request.Intelligence, request.CritChance);

        await _characterRepository.UpdateAsync(character, cancellationToken).ConfigureAwait(false);

        return CharacterOutput.FromEntity(character, DateTime.UtcNow);
    }
}
