namespace BackBase.Application.Commands.CreateGuild;

using BackBase.Application.DTOs.Output;
using MediatR;

public sealed record CreateGuildCommand(Guid FounderUserId, string Name, string? Description) : IRequest<GuildOutput>;
