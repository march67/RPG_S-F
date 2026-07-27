namespace BackBase.API.DTOs;

public sealed record StartSimulationCombatRequestDto(Guid AttackerEnemyId, Guid DefenderEnemyId);
