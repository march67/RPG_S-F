using BackBase.Application.Constants;
using BackBase.Application.DTOs.Output;
using BackBase.Application.Exceptions;
using BackBase.Domain.Interfaces;
using MediatR;

namespace BackBase.Application.Queries.GetCharacterInventory;

public sealed class GetCharacterInventoryQueryHandler
    : IRequestHandler<GetCharacterInventoryQuery, IReadOnlyList<ItemOutput>>
{
    private readonly ICharacterRepository _characterRepository;
    private readonly IItemRepository _itemRepository;

    public GetCharacterInventoryQueryHandler(
        ICharacterRepository characterRepository,
        IItemRepository itemRepository)
    {
        _characterRepository = characterRepository;
        _itemRepository = itemRepository;
    }

    public async Task<IReadOnlyList<ItemOutput>> Handle(
        GetCharacterInventoryQuery request,
        CancellationToken cancellationToken)
    {
        var character = await _characterRepository
            .GetByIdAsync(request.CharacterId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException(CharacterErrorMessages.CharacterNotFound);

        if (!request.IsAdmin && character.UserId != request.RequestingUserId)
            throw new ForbiddenException(CharacterErrorMessages.CharacterAccessForbidden);

        var items = await _itemRepository
            .GetByCharacterIdAsync(request.CharacterId, request.EquippedOnly, cancellationToken)
            .ConfigureAwait(false);

        return items.Select(ItemOutput.FromEntity).ToList();
    }
}
