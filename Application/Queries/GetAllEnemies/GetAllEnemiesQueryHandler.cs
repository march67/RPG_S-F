namespace BackBase.Application.Queries.GetAllEnemies;

using BackBase.Application.DTOs.Output;
using BackBase.Domain.Interfaces;
using MediatR;

public sealed class GetAllEnemiesQueryHandler : IRequestHandler<GetAllEnemiesQuery, IReadOnlyList<EnemyOutput>>
{
    private readonly IEnemyRepository _repository;

    public GetAllEnemiesQueryHandler(IEnemyRepository repository)
    {
        _repository = repository;
    }

    public async Task<IReadOnlyList<EnemyOutput>> Handle(GetAllEnemiesQuery request, CancellationToken cancellationToken)
    {
        var enemies = await _repository.GetAllAsync(cancellationToken).ConfigureAwait(false);
        return enemies.Select(EnemyOutput.FromEntity).ToList().AsReadOnly();
    }
}
