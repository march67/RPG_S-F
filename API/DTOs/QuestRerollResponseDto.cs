using BackBase.Application.DTOs.Output;
using BackBase.Domain.Enums;

namespace BackBase.API.DTOs;

public sealed record QuestRerollResponseDto(
    Guid Id,
    QuestSlotState State,
    DateTime AvailableAt)
{
    public static QuestRerollResponseDto FromOutput(RerollQuestOutput output) =>
        new(output.Id, output.State, output.AvailableAt);
}
