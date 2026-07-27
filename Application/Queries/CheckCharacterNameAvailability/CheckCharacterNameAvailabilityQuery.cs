namespace BackBase.Application.Queries.CheckCharacterNameAvailability;

using BackBase.Application.DTOs.Output;
using MediatR;

public record CheckCharacterNameAvailabilityQuery(string Name) : IRequest<CharacterNameAvailabilityOutput>;
