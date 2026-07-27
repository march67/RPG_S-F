using BackBase.Application.Constants;
using BackBase.Application.DTOs.Output;
using BackBase.Application.Exceptions;
using BackBase.Domain.Interfaces;
using MediatR;

namespace BackBase.Application.Commands.SetTestGold;

public sealed class SetTestGoldCommandHandler
    : IRequestHandler<SetTestGoldCommand, CharacterOutput>
{
    private readonly ICharacterRepository _characterRepository;

    public SetTestGoldCommandHandler(ICharacterRepository characterRepository)
    {
        _characterRepository = characterRepository;
    }

    public async Task<CharacterOutput> Handle(SetTestGoldCommand request, CancellationToken cancellationToken)
    {
        var character = await _characterRepository
            .GetByUserIdWithItemsAsync(request.UserId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException(CharacterErrorMessages.CharacterNotFound);

        character.SetGold(request.Gold);

        await _characterRepository.UpdateAsync(character, cancellationToken).ConfigureAwait(false);

        return CharacterOutput.FromEntity(character, DateTime.UtcNow);
    }
}
