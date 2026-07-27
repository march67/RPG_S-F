using BackBase.Application.Constants;
using BackBase.Application.DTOs.Output;
using BackBase.Application.Exceptions;
using BackBase.Domain.Entities;
using BackBase.Domain.Enums;
using BackBase.Domain.Interfaces;
using BackBase.Domain.Services;
using MediatR;

namespace BackBase.Application.Commands.GrantTestItem;

public sealed class GrantTestItemCommandHandler
    : IRequestHandler<GrantTestItemCommand, ItemOutput>
{
    private readonly ICharacterRepository _characterRepository;
    private readonly IRandomSource _rng;

    public GrantTestItemCommandHandler(ICharacterRepository characterRepository, IRandomSource rng)
    {
        _characterRepository = characterRepository;
        _rng = rng;
    }

    public async Task<ItemOutput> Handle(GrantTestItemCommand request, CancellationToken cancellationToken)
    {
        var character = await _characterRepository
            .GetByIdWithItemsAsync(request.CharacterId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException(CharacterErrorMessages.CharacterNotFound);

        if (character.UserId != request.RequestingUserId)
            throw new ForbiddenException(CharacterErrorMessages.CharacterAccessForbidden);

        var generated = ItemGenerator.Generate(character.Level, character.Class, request.Rarity, request.Slot, _rng);
        var item = Item.FromGenerated(generated, character.Id);

        if (character.TryAddItem(item) == AddItemResult.InventoryFull)
            throw new ConflictException(ItemErrorMessages.InventoryFull);

        await _characterRepository.UpdateAsync(character, cancellationToken).ConfigureAwait(false);

        return ItemOutput.FromEntity(item);
    }
}
