namespace BackBase.Application.Queries.GetEnemyById;

using BackBase.Application.Constants;
using BackBase.Application.DTOs.Output;
using BackBase.Application.Exceptions;
using BackBase.Domain.Interfaces;
using MediatR;

public sealed class GetEnemyByIdQueryHandler : IRequestHandler<GetEnemyByIdQuery, EnemyOutput>
{
    private readonly IEnemyRepository _repository;

    public GetEnemyByIdQueryHandler(IEnemyRepository repository)
    {
        _repository = repository;
    }

    public async Task<EnemyOutput> Handle(GetEnemyByIdQuery request, CancellationToken cancellationToken)
    {
        var enemy = await _repository.GetByIdAsync(request.Id, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException(EnemyErrorMessages.EnemyNotFound);

        return EnemyOutput.FromEntity(enemy);
    }
}
