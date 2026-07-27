using BackBase.Application.DTOs.Output;
using MediatR;

namespace BackBase.Application.Commands.SetTestLevel;

public sealed record SetTestLevelCommand(Guid UserId, int Level) : IRequest<CharacterOutput>;
