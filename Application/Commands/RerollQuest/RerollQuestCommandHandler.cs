namespace BackBase.Application.Commands.RerollQuest;

using BackBase.Application.Constants;
using BackBase.Application.DTOs.Output;
using BackBase.Application.Exceptions;
using BackBase.Domain.Enums;
using BackBase.Domain.Interfaces;
using BackBase.Domain.Services;
using MediatR;

public sealed class RerollQuestCommandHandler : IRequestHandler<RerollQuestCommand, RerollQuestOutput>
{
    private readonly ICharacterRepository _characterRepository;
    private readonly IRandomSource _randomSource;

    public RerollQuestCommandHandler(
        ICharacterRepository characterRepository,
        IRandomSource randomSource)
    {
        _characterRepository = characterRepository;
        _randomSource = randomSource;
    }

    public async Task<RerollQuestOutput> Handle(RerollQuestCommand request, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;

        var character = await _characterRepository
            .GetByUserIdWithQuestsAsync(request.UserId, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException(CharacterErrorMessages.CharacterNotFound);

        var quest = character.Quests.FirstOrDefault(q => q.Id == request.QuestId)
            ?? throw new NotFoundException(QuestErrorMessages.QuestNotFound);

        if (!quest.IsAvailableAt(now))
            throw new ConflictException(QuestErrorMessages.QuestNotAvailable);

        quest.StartRerollCooldown(now);

        var excludedTitles = character.QuestTitlesExcluding(request.QuestId);

        var regenerated = QuestGenerator.GenerateOne(character.Level, excludedTitles, _randomSource);
        quest.Refresh(regenerated);

        await _characterRepository.UpdateAsync(character, cancellationToken).ConfigureAwait(false);

        return new RerollQuestOutput(quest.Id, QuestSlotState.Pending, quest.AvailableAt!.Value);
    }
}
