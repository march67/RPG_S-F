using BackBase.Application.Constants;
using BackBase.Application.Exceptions;
using BackBase.Domain.Interfaces;
using MediatR;

namespace BackBase.Application.Commands.UnequipItem;

public sealed class UnequipItemCommandHandler : IRequestHandler<UnequipItemCommand>
{
    private readonly ICharacterRepository _characterRepository;

    public UnequipItemCommandHandler(ICharacterRepository characterRepository)
    {
        _characterRepository = characterRepository;
    }

    public async Task Handle(UnequipItemCommand request, CancellationToken cancellationToken)
    {
        var character = await _characterRepository
            .GetByUserIdWithItemsAsync(request.UserId, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException(CharacterErrorMessages.CharacterNotFound);

        if (character.Items.All(i => i.Id != request.ItemId))
            throw new NotFoundException(ItemErrorMessages.ItemNotFound);

        character.Unequip(request.ItemId);

        await _characterRepository.UpdateAsync(character, cancellationToken).ConfigureAwait(false);
    }
}
