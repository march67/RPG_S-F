using MediatR;

namespace BackBase.Application.Commands.EquipItem;

public sealed record EquipItemCommand(Guid UserId, Guid ItemId) : IRequest;
