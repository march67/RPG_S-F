namespace BackBase.Application.Queries.GetMyQuests;

using BackBase.Application.Constants;
using BackBase.Application.DTOs.Output;
using BackBase.Application.Exceptions;
using BackBase.Domain.Interfaces;
using MediatR;

public sealed class GetMyQuestsQueryHandler : IRequestHandler<GetMyQuestsQuery, MyQuestsOutput>
{
    private readonly ICharacterRepository _repository;

    public GetMyQuestsQueryHandler(ICharacterRepository repository)
    {
        _repository = repository;
    }

    public async Task<MyQuestsOutput> Handle(GetMyQuestsQuery request, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;

        var character = await _repository.GetByUserIdWithQuestsAsync(request.UserId, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException(CharacterErrorMessages.CharacterNotFound);

        var quests = character.Quests
            .OrderBy(quest => quest.Rank)
            .ThenBy(quest => quest.Id)
            .Select(quest => QuestOutput.FromEntity(quest, now))
            .ToList();

        return new MyQuestsOutput(CharacterEnergyOutput.FromValueObject(character.EnergyAt(now)), quests);
    }
}
