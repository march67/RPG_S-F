using BackBase.Application.DTOs.Output;
using MediatR;

namespace BackBase.Application.Commands.SetTestGold;

public sealed record SetTestGoldCommand(Guid UserId, long Gold) : IRequest<CharacterOutput>;
