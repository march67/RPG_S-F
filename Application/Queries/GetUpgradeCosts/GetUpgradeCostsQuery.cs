using BackBase.Application.DTOs.Output;
using MediatR;

namespace BackBase.Application.Queries.GetUpgradeCosts;

public sealed record GetUpgradeCostsQuery(Guid UserId) : IRequest<UpgradeCostsOutput>;
