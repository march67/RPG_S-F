namespace BackBase.Application.Constants;

public static class QuestErrorMessages
{
    public const string CountOutOfRange = "Count must be between 1 and 4";
    public const string InvalidRank = "Invalid quest rank";
    public const string LevelOutOfRange = "Level must be between 1 and 100";
    public const string QuestNotFound = "Quest not found";
    public const string QuestNotAvailable = "Quest is on cooldown and not yet available";
    public const string QuestIdRequired = "Quest id is required";
}
