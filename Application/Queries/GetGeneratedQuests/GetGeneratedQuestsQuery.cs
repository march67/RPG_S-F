using BackBase.Application.DTOs.Output;
using MediatR;

namespace BackBase.Application.Queries.GetGeneratedQuests;

public sealed record GetGeneratedQuestsQuery(Guid UserId, int Count)
    : IRequest<IReadOnlyList<GeneratedQuestOutput>>;
