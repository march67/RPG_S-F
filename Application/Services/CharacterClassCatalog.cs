using BackBase.Application.DTOs.Output;
using BackBase.Domain.Constants;

namespace BackBase.Application.Services;

public static class CharacterClassCatalog
{
    private static readonly Lazy<IReadOnlyList<CharacterClassOutput>> _cache = new(BuildList);

    public static IReadOnlyList<CharacterClassOutput> GetAll() => _cache.Value;

    private static IReadOnlyList<CharacterClassOutput> BuildList()
    {
        return CharacterClassDefinitions.Profiles
            .Select(kvp => CharacterClassOutput.FromProfile(kvp.Key, kvp.Value))
            .ToList()
            .AsReadOnly();
    }
}
