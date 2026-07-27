using MediatR;

namespace BackBase.Application.Commands.UnequipItem;

public sealed record UnequipItemCommand(Guid UserId, Guid ItemId) : IRequest;
