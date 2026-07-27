namespace BackBase.Domain.Constants;

public static class QuestDomainErrors
{
    public const string CharacterIdRequired = "A quest must belong to a character.";
    public const string SlotsAlreadySeeded = "Quest slots have already been seeded for this character.";
    public const string NonPositiveRankWeightTotal =
        "Quest rank weighting must yield a positive total weight; check the rank weighting table.";
}
