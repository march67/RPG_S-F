namespace BackBase.Application.Commands.CreateCharacter;

using BackBase.Application.DTOs.Output;
using BackBase.Domain.Enums;
using MediatR;

public record CreateCharacterCommand(Guid UserId, string Name, CharacterClass Class) : IRequest<CharacterOutput>;
