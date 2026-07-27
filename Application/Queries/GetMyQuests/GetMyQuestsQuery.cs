namespace BackBase.Application.Queries.GetMyQuests;

using BackBase.Application.DTOs.Output;
using MediatR;

public sealed record GetMyQuestsQuery(Guid UserId) : IRequest<MyQuestsOutput>;
