namespace BackBase.Application.Queries.GetCharacterById;

using BackBase.Application.DTOs.Output;
using MediatR;

public record GetCharacterByIdQuery(Guid Id, Guid RequestingUserId) : IRequest<CharacterOutput>;
