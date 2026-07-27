using BackBase.Application.DTOs.Output;
using BackBase.Domain.Enums;
using MediatR;

namespace BackBase.Application.Commands.GrantTestItem;

public sealed record GrantTestItemCommand(
    Guid CharacterId,
    Guid RequestingUserId,
    ItemRarity Rarity,
    ItemSlot Slot) : IRequest<ItemOutput>;
