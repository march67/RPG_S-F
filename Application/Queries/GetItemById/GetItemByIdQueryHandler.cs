using BackBase.Application.Constants;
using BackBase.Application.DTOs.Output;
using BackBase.Application.Exceptions;
using BackBase.Domain.Interfaces;
using MediatR;

namespace BackBase.Application.Queries.GetItemById;

public sealed class GetItemByIdQueryHandler : IRequestHandler<GetItemByIdQuery, ItemOutput>
{
    private readonly IItemRepository _itemRepository;
    private readonly ICharacterRepository _characterRepository;

    public GetItemByIdQueryHandler(
        IItemRepository itemRepository,
        ICharacterRepository characterRepository)
    {
        _itemRepository = itemRepository;
        _characterRepository = characterRepository;
    }

    public async Task<ItemOutput> Handle(GetItemByIdQuery request, CancellationToken cancellationToken)
    {
        var item = await _itemRepository
            .GetByIdAsync(request.ItemId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException(ItemErrorMessages.ItemNotFound);

        var character = await _characterRepository
            .GetByIdAsync(item.CharacterId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException(ItemErrorMessages.ItemNotFound);

        if (!request.IsAdmin && character.UserId != request.RequestingUserId)
            throw new ForbiddenException(ItemErrorMessages.ItemAccessForbidden);

        return ItemOutput.FromEntity(item);
    }
}
