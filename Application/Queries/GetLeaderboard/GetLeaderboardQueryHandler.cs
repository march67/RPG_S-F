namespace BackBase.Application.Queries.GetLeaderboard;

using BackBase.Application.Constants;
using BackBase.Application.DTOs.Output;
using BackBase.Application.Exceptions;
using BackBase.Domain.Interfaces;
using MediatR;

public sealed class GetLeaderboardQueryHandler : IRequestHandler<GetLeaderboardQuery, LeaderboardOutput>
{
    private readonly ICharacterRepository _repository;

    public GetLeaderboardQueryHandler(ICharacterRepository repository)
    {
        _repository = repository;
    }

    public async Task<LeaderboardOutput> Handle(GetLeaderboardQuery request, CancellationToken cancellationToken)
    {
        var window = Math.Clamp(
            request.Window ?? LeaderboardConstants.DefaultWindow,
            LeaderboardConstants.MinWindow,
            LeaderboardConstants.MaxWindow);

        var result = await _repository.GetEloLeaderboardWindowAsync(request.UserId, window, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException(CharacterErrorMessages.CharacterNotFound);

        return LeaderboardOutput.FromWindow(result);
    }
}
