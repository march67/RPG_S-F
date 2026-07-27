using BackBase.Application.DTOs.Output;
using MediatR;

namespace BackBase.Application.Queries.GetItemById;

public sealed record GetItemByIdQuery(
    Guid ItemId,
    Guid RequestingUserId,
    bool IsAdmin) : IRequest<ItemOutput>;
