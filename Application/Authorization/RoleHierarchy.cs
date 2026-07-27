using BackBase.Application.Enums;

namespace BackBase.Application.Authorization;

public static class RoleHierarchy
{
    private static readonly Dictionary<string, RoleLevel> RoleLevels =
        Enum.GetValues<RoleLevel>()
            .ToDictionary(level => level.ToString(), level => level, StringComparer.OrdinalIgnoreCase);

    public static bool TryGetLevel(string roleName, out RoleLevel level)
    {
        return RoleLevels.TryGetValue(roleName, out level);
    }

    public static RoleLevel GetHighestLevel(IEnumerable<string> roleNames)
    {
        var highestLevel = RoleLevel.Member;

        foreach (var roleName in roleNames)
        {
            if (TryGetLevel(roleName, out var level) && level > highestLevel)
                highestLevel = level;
        }

        return highestLevel;
    }
}
