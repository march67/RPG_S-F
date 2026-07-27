using BackBase.Domain.Enums;

namespace BackBase.Application.DTOs.Output;

public sealed record RerollQuestOutput(Guid Id, QuestSlotState State, DateTime AvailableAt);
