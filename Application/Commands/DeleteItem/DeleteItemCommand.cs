using MediatR;

namespace BackBase.Application.Commands.DeleteItem;

public sealed record DeleteItemCommand(Guid UserId, Guid ItemId) : IRequest;
