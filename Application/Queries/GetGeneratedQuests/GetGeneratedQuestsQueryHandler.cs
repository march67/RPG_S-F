using BackBase.Application.Constants;
using BackBase.Application.DTOs.Output;
using BackBase.Application.Exceptions;
using BackBase.Domain.Interfaces;
using BackBase.Domain.Services;
using MediatR;

namespace BackBase.Application.Queries.GetGeneratedQuests;

public sealed class GetGeneratedQuestsQueryHandler
    : IRequestHandler<GetGeneratedQuestsQuery, IReadOnlyList<GeneratedQuestOutput>>
{
    private readonly ICharacterRepository _repository;
    private readonly IRandomSource _rng;

    public GetGeneratedQuestsQueryHandler(ICharacterRepository repository, IRandomSource rng)
    {
        _repository = repository;
        _rng = rng;
    }

    public async Task<IReadOnlyList<GeneratedQuestOutput>> Handle(
        GetGeneratedQuestsQuery request,
        CancellationToken cancellationToken)
    {
        var character = await _repository.GetByUserIdAsync(request.UserId, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException(CharacterErrorMessages.CharacterNotFound);

        var quests = QuestGenerator.Generate(character.Level, request.Count, _rng);
        return quests.Select(GeneratedQuestOutput.FromGenerated).ToList();
    }
}
