using BackBase.Application.Constants;
using BackBase.Application.DTOs.Output;
using BackBase.Application.Exceptions;
using BackBase.Domain.Interfaces;
using BackBase.Domain.Services;
using MediatR;

namespace BackBase.Application.Queries.GetGeneratedEnemy;

public sealed class GetGeneratedEnemyQueryHandler : IRequestHandler<GetGeneratedEnemyQuery, GeneratedEnemyOutput>
{
    private readonly ICharacterRepository _repository;
    private readonly IRandomSource _rng;

    public GetGeneratedEnemyQueryHandler(ICharacterRepository repository, IRandomSource rng)
    {
        _repository = repository;
        _rng = rng;
    }

    public async Task<GeneratedEnemyOutput> Handle(
        GetGeneratedEnemyQuery request,
        CancellationToken cancellationToken)
    {
        int level;
        if (request.Level.HasValue)
        {
            level = request.Level.Value;
        }
        else
        {
            var character = await _repository.GetByUserIdAsync(request.UserId, cancellationToken).ConfigureAwait(false)
                ?? throw new NotFoundException(CharacterErrorMessages.CharacterNotFound);
            level = character.Level;
        }

        var enemy = EnemyGenerator.Generate(level, request.Rank, _rng);
        return GeneratedEnemyOutput.FromGenerated(enemy);
    }
}
