using BackBase.Domain.Enums;

namespace BackBase.API.DTOs;

public record CreateCharacterRequestDto(string Name, CharacterClass Class);
