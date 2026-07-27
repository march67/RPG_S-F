namespace BackBase.Application.Queries.GetMyCharacter;

using BackBase.Application.DTOs.Output;
using MediatR;

public record GetMyCharacterQuery(Guid UserId) : IRequest<CharacterOutput>;
