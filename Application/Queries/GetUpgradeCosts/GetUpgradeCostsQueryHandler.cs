using BackBase.Application.Constants;
using BackBase.Application.DTOs.Output;
using BackBase.Application.Exceptions;
using BackBase.Domain.Interfaces;
using BackBase.Domain.Services;
using MediatR;

namespace BackBase.Application.Queries.GetUpgradeCosts;

public sealed class GetUpgradeCostsQueryHandler : IRequestHandler<GetUpgradeCostsQuery, UpgradeCostsOutput>
{
    private readonly ICharacterRepository _repository;

    public GetUpgradeCostsQueryHandler(ICharacterRepository repository)
    {
        _repository = repository;
    }

    public async Task<UpgradeCostsOutput> Handle(GetUpgradeCostsQuery request, CancellationToken cancellationToken)
    {
        var character = await _repository.GetByUserIdAsync(request.UserId, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException(CharacterErrorMessages.CharacterNotFound);

        var costs = UpgradeCostsCalculator.For(character);
        return new UpgradeCostsOutput(costs.Strength, costs.Agility, costs.Intelligence, costs.CritChance);
    }
}
