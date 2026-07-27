using BackBase.Application.Constants;
using BackBase.Application.Exceptions;
using BackBase.Domain.Interfaces;
using MediatR;

namespace BackBase.Application.Commands.DeleteItem;

public sealed class DeleteItemCommandHandler : IRequestHandler<DeleteItemCommand>
{
    private readonly ICharacterRepository _characterRepository;

    public DeleteItemCommandHandler(ICharacterRepository characterRepository)
    {
        _characterRepository = characterRepository;
    }

    public async Task Handle(DeleteItemCommand request, CancellationToken cancellationToken)
    {
        var character = await _characterRepository
            .GetByUserIdWithItemsAsync(request.UserId, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException(CharacterErrorMessages.CharacterNotFound);

        var item = character.Items.FirstOrDefault(i => i.Id == request.ItemId)
            ?? throw new NotFoundException(ItemErrorMessages.ItemNotFound);

        if (item.IsEquipped)
            throw new ConflictException(ItemErrorMessages.CannotDeleteEquippedItem);

        character.RemoveItem(request.ItemId);

        await _characterRepository.UpdateAsync(character, cancellationToken).ConfigureAwait(false);
    }
}
