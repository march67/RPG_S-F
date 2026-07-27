using BackBase.Application.DTOs.Output;
using BackBase.Domain.Enums;
using MediatR;

namespace BackBase.Application.Queries.GetGeneratedItem;

public sealed record GetGeneratedItemQuery(
    Guid UserId,
    CharacterClass CharacterClass,
    ItemRarity Rarity,
    ItemSlot Slot,
    int? Level)
    : IRequest<GeneratedItemOutput>;
