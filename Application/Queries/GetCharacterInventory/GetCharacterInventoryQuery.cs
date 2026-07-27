using BackBase.Application.DTOs.Output;
using MediatR;

namespace BackBase.Application.Queries.GetCharacterInventory;

public sealed record GetCharacterInventoryQuery(
    Guid CharacterId,
    Guid RequestingUserId,
    bool IsAdmin,
    bool? EquippedOnly = null) : IRequest<IReadOnlyList<ItemOutput>>;
