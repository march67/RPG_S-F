namespace BackBase.Application.Commands.CreateCharacter;

using BackBase.Application.Constants;
using BackBase.Application.DTOs.Output;
using BackBase.Application.Exceptions;
using BackBase.Domain.Entities;
using BackBase.Domain.Interfaces;
using BackBase.Domain.Constants;
using BackBase.Domain.Services;
using BackBase.Domain.ValueObjects;
using MediatR;

public sealed class CreateCharacterCommandHandler : IRequestHandler<CreateCharacterCommand, CharacterOutput>
{
    private readonly ICharacterRepository _repository;
    private readonly IRandomSource _rng;

    public CreateCharacterCommandHandler(ICharacterRepository repository, IRandomSource rng)
    {
        _repository = repository;
        _rng = rng;
    }

    public async Task<CharacterOutput> Handle(CreateCharacterCommand request, CancellationToken cancellationToken)
    {
        if (await _repository.ExistsByUserIdAsync(request.UserId, cancellationToken).ConfigureAwait(false))
            throw new ConflictException(CharacterErrorMessages.UserAlreadyHasCharacter);

        var normalized = Character.NormalizeName(request.Name);
        if (await _repository.ExistsByNameAsync(normalized, cancellationToken).ConfigureAwait(false))
            throw new ConflictException(CharacterErrorMessages.NameAlreadyTaken);

        var utcNow = DateTime.UtcNow;
        var character = Character.Create(request.Name, request.Class, request.UserId, utcNow);

        var quests = new List<GeneratedQuest>(QuestSlotConstants.SlotCount);
        var usedTitles = new HashSet<string>();
        for (var slot = 0; slot < QuestSlotConstants.SlotCount; slot++)
        {
            var quest = QuestGenerator.GenerateOne(character.Level, usedTitles, _rng);
            usedTitles.Add(quest.Title);
            quests.Add(quest);
        }

        character.SeedQuestSlots(quests);

        await _repository.AddAsync(character, cancellationToken).ConfigureAwait(false);

        return CharacterOutput.FromEntity(character, utcNow);
    }
}
