using BackBase.Application.Enums;

namespace BackBase.Application.Constants;

public static class AppRoles
{
    // Ordered, comparable tiers backed by the RoleLevel enum.
    public const string Member = nameof(RoleLevel.Member);
    public const string Moderator = nameof(RoleLevel.Moderator);
    public const string Admin = nameof(RoleLevel.Admin);
    public const string SuperAdmin = nameof(RoleLevel.SuperAdmin);

    // Capability role: orthogonal to the ladder. Do NOT add to the RoleLevel enum.
    public const string Tester = "Tester";

    public static readonly IReadOnlyList<string> All =
        new[] { Member, Moderator, Admin, SuperAdmin, Tester };
}
