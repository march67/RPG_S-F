using BackBase.Application.Constants;
using BackBase.Application.Exceptions;
using BackBase.Domain.Interfaces;
using MediatR;

namespace BackBase.Application.Commands.EquipItem;

public sealed class EquipItemCommandHandler : IRequestHandler<EquipItemCommand>
{
    private readonly ICharacterRepository _characterRepository;

    public EquipItemCommandHandler(ICharacterRepository characterRepository)
    {
        _characterRepository = characterRepository;
    }

    public async Task Handle(EquipItemCommand request, CancellationToken cancellationToken)
    {
        var character = await _characterRepository
            .GetByUserIdWithItemsAsync(request.UserId, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException(CharacterErrorMessages.CharacterNotFound);

        if (character.Items.All(i => i.Id != request.ItemId))
            throw new NotFoundException(ItemErrorMessages.ItemNotFound);

        character.Equip(request.ItemId);

        await _characterRepository.UpdateAsync(character, cancellationToken).ConfigureAwait(false);
    }
}
