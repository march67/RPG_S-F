namespace BackBase.Application.Queries.GetCombatLogs;

using BackBase.Application.DTOs.Output;
using MediatR;

public sealed record GetCombatLogsQuery(Guid RequestingUserId, int Page, int PageSize) : IRequest<PagedResult<CombatLogListItemOutput>>;
