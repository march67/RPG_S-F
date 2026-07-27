using BackBase.Domain.Common;
using BackBase.Domain.Constants;
using BackBase.Domain.Enums;
using BackBase.Domain.ValueObjects;

namespace BackBase.Domain.Entities;

public sealed class Quest : Entity
{
    public Guid CharacterId { get; private set; }
    public QuestRank Rank { get; private set; }
    public int Cost { get; private set; }
    public long Xp { get; private set; }
    public long Gold { get; private set; }
    public GeneratedEnemy Enemy { get; private set; }
    public string Title { get; private set; }
    public string Description { get; private set; }
    public DateTime? AvailableAt { get; private set; }

    private Quest()
    {
        Enemy = null!;
        Title = null!;
        Description = null!;
    }

    public static Quest FromGenerated(GeneratedQuest generated, Guid characterId)
    {
        ArgumentNullException.ThrowIfNull(generated);
        if (characterId == Guid.Empty)
            throw new DomainException(QuestDomainErrors.CharacterIdRequired);

        return new Quest
        {
            Id = Guid.NewGuid(),
            CharacterId = characterId,
            Rank = generated.Rank,
            Cost = generated.Cost,
            Xp = generated.Xp,
            Gold = generated.Gold,
            Enemy = generated.Enemy,
            Title = generated.Title,
            Description = generated.Description,
            AvailableAt = null
        };
    }

    public bool IsAvailableAt(DateTime utcNow) =>
        AvailableAt is null || AvailableAt.Value <= utcNow;

    public void StartCooldown(DateTime utcNow) =>
        AvailableAt = utcNow + QuestSlotConstants.CooldownFor(Rank);

    public void StartRerollCooldown(DateTime utcNow) =>
        AvailableAt = utcNow + QuestSlotConstants.RerollCooldownFor(Rank);

    public void Refresh(GeneratedQuest generated)
    {
        ArgumentNullException.ThrowIfNull(generated);

        Rank = generated.Rank;
        Cost = generated.Cost;
        Xp = generated.Xp;
        Gold = generated.Gold;
        Enemy = generated.Enemy;
        Title = generated.Title;
        Description = generated.Description;
    }
}
