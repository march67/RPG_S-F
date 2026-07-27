using BackBase.Application.DTOs.Output;
using BackBase.Domain.Enums;
using MediatR;

namespace BackBase.Application.Commands.UpgradeAttribute;

public sealed record UpgradeAttributeCommand(Guid UserId, UpgradeableStat Stat) : IRequest<CharacterOutput>;
