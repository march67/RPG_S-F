using BackBase.Application.Constants;
using BackBase.Application.DTOs.Output;
using BackBase.Application.Exceptions;
using BackBase.Domain.Interfaces;
using MediatR;

namespace BackBase.Application.Commands.SetTestLevel;

public sealed class SetTestLevelCommandHandler
    : IRequestHandler<SetTestLevelCommand, CharacterOutput>
{
    private readonly ICharacterRepository _characterRepository;

    public SetTestLevelCommandHandler(ICharacterRepository characterRepository)
    {
        _characterRepository = characterRepository;
    }

    public async Task<CharacterOutput> Handle(SetTestLevelCommand request, CancellationToken cancellationToken)
    {
        var character = await _characterRepository
            .GetByUserIdWithItemsAsync(request.UserId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException(CharacterErrorMessages.CharacterNotFound);

        character.SetLevel(request.Level);

        await _characterRepository.UpdateAsync(character, cancellationToken).ConfigureAwait(false);

        return CharacterOutput.FromEntity(character, DateTime.UtcNow);
    }
}
