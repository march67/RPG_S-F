namespace BackBase.Application.Commands.CompleteQuest;

using BackBase.Application.Constants;
using BackBase.Application.DTOs.Output;
using BackBase.Application.Exceptions;
using BackBase.Domain.Entities;
using BackBase.Domain.Enums;
using BackBase.Domain.Interfaces;
using BackBase.Domain.Services;
using BackBase.Domain.ValueObjects;
using MediatR;

public sealed class CompleteQuestCommandHandler : IRequestHandler<CompleteQuestCommand, CompleteQuestResult>
{
    private readonly ICharacterRepository _characterRepository;
    private readonly IRandomSource _randomSource;
    private readonly ICombatLogRepository _combatLogRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CompleteQuestCommandHandler(
        ICharacterRepository characterRepository,
        IRandomSource randomSource,
        ICombatLogRepository combatLogRepository,
        IUnitOfWork unitOfWork)
    {
        _characterRepository = characterRepository;
        _randomSource = randomSource;
        _combatLogRepository = combatLogRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<CompleteQuestResult> Handle(CompleteQuestCommand request, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;

        var character = await _characterRepository
            .GetByUserIdWithItemsAndQuestsAsync(request.UserId, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException(CharacterErrorMessages.CharacterNotFound);

        var quest = character.Quests.FirstOrDefault(q => q.Id == request.QuestId)
            ?? throw new NotFoundException(QuestErrorMessages.QuestNotFound);

        if (!quest.IsAvailableAt(now))
            throw new ConflictException(QuestErrorMessages.QuestNotAvailable);

        character.SpendEnergy(quest.Cost, now);

        var attacker = CombatantSnapshot.FromCharacter(character);
        var defender = CombatantSnapshot.FromGeneratedEnemy(quest.Enemy);

        var result = CombatEngine.Resolve(attacker, defender, _randomSource);
        var isVictory = result.Outcome == CombatOutcome.AttackerWins;

        var xpGained = isVictory ? quest.Xp : 0L;
        var goldGained = isVictory ? quest.Gold : 0L;

        var combatLog = CombatLog.CreatePveAgainstGeneratedEnemy(
            character.Id,
            quest.Enemy.Name,
            result.Outcome,
            result.Turns,
            (int)xpGained,
            (int)goldGained,
            now);
        await _combatLogRepository.AddAsync(combatLog, cancellationToken).ConfigureAwait(false);

        var previousLevel = character.Level;

        ItemOutput? droppedItem = null;
        var isInventoryFull = false;

        if (isVictory)
        {
            if (quest.Xp > 0) character.AddExperience(quest.Xp);
            if (quest.Gold > 0) character.AddGold(quest.Gold);

            if (character.IsInventoryFull)
            {
                isInventoryFull = true;
            }
            else
            {
                var generated = LootGenerator.TryGenerateDrop(
                    character.Level, character.Class, quest.Rank, _randomSource);
                if (generated is not null)
                {
                    var item = Item.FromGenerated(generated, character.Id);
                    character.TryAddItem(item);
                    droppedItem = ItemOutput.FromEntity(item);
                }
            }
        }

        quest.StartCooldown(now);

        var excludedTitles = character.QuestTitlesExcluding(request.QuestId);

        var regenerated = QuestGenerator.GenerateOne(character.Level, excludedTitles, _randomSource);
        quest.Refresh(regenerated);

        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return new CompleteQuestResult(
            isVictory,
            CombatOutput.FromResult(result),
            xpGained,
            goldGained,
            character.CurrentEnergy(now),
            new QuestCharacterProgressOutput(
                previousLevel,
                character.Level,
                character.Xp,
                character.Gold,
                LevelProgressionOutput.FromEntity(character)),
            droppedItem,
            isInventoryFull);
    }
}
