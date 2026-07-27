namespace BackBase.API.IntegrationTests.Helpers;

public static class TestConstants
{
    public const string ValidPassword = "StrongPass1";

    public static class Urls
    {
        public const string Register = "/api/auth/register";
        public const string Login = "/api/auth/login";
        public const string Logout = "/api/auth/logout";
        public const string RefreshToken = "/api/auth/refresh-token";
        public const string GoogleLogin = "/api/auth/google";
        public const string SetPassword = "/api/auth/set-password";
        public const string MyProfile = "/api/account/me";
        public const string ChangePassword = "/api/account/me/change-password";
        public const string Deactivate = "/api/account/me/deactivate";
        public const string RolesBase = "/api/roles";
        public const string CharactersBase = "/api/characters";
        public const string MyCharacter = "/api/characters/me";
        public const string CharacterClasses = "/api/characters/classes";
        public const string MyUpgradeCosts = "/api/characters/me/upgrade-costs";
        public const string AttributeUpgrades = "/api/characters/me/attribute-upgrades";
        public const string EnemiesBase = "/api/enemies";
        public const string MyQuests = "/api/quests";
        public const string GeneratedQuests = "/api/quests/generated";
        public const string GeneratedEnemy = "/api/enemies/generated";
        public const string GeneratedItem = "/api/items/generated";
        public const string ItemsBase = "/api/items";
        public const string AdminBase = "/api/admin";
        public const string AdminCombatBalance = "/api/admin/combat-balance";
        public const string TestBase = "/api/test";
        public const string TestGeneratedEnemyCombat = "/api/test/combats/generated-enemy";
        public const string TestSetGold = "/api/test/characters/me/gold";
        public const string TestSetLevel = "/api/test/characters/me/level";
        public const string TestSetStats = "/api/test/characters/me/stats";
        public const string CombatsBase = "/api/combats";
        public const string CombatPve = "/api/combats/pve";
        public const string CombatPvp = "/api/combats/pvp";
        public const string CombatSimulations = "/api/combats/simulations";
        public const string Leaderboard = "/api/leaderboard";
        public const string GuildsBase = "/api/guilds";
        public const string MyGuild = "/api/guilds/mine";

        public static string GuildById(Guid id) => $"{GuildsBase}/{id}";

        public static string LeaderboardWithWindow(int window) => $"{Leaderboard}?window={window}";

        public const string LeaderboardTop = "/api/leaderboard/top";

        public static string LeaderboardTopWith(int? page = null, int? pageSize = null)
        {
            var query = new List<string>();
            if (page is not null)
            {
                query.Add($"page={page.Value}");
            }

            if (pageSize is not null)
            {
                query.Add($"pageSize={pageSize.Value}");
            }

            return query.Count == 0 ? LeaderboardTop : $"{LeaderboardTop}?{string.Join("&", query)}";
        }

        private const string AccountBase = "/api/account";

        public static string UserProfile(Guid userId) => $"{AccountBase}/{userId}";
        public static string ReactivateAccount(Guid userId) => $"{AccountBase}/{userId}/reactivate";
        public static string UserRole(Guid userId) => $"{RolesBase}/{userId}";
        public static string UserTesterRole(Guid userId) => $"{RolesBase}/{userId}/tester";
        public static string CharacterById(Guid id) => $"{CharactersBase}/{id}";
        public static string EnemyById(Guid id) => $"{EnemiesBase}/{id}";
        public static string CharacterInventory(Guid characterId) => $"{CharactersBase}/{characterId}/inventory";
        public static string ItemById(Guid itemId) => $"{ItemsBase}/{itemId}";
        public static string TestGrantItem(Guid characterId) => $"{TestBase}/characters/{characterId}/items";

        public static string CharacterNameAvailability(string name)
            => $"{CharactersBase}/name-availability?name={Uri.EscapeDataString(name)}";

        public static string GeneratedQuestsWithCount(int count) => $"{GeneratedQuests}?count={count}";

        public static string CombatBalanceWith(IEnumerable<int>? levels, int? samples = null, int? seed = null)
            => CombatBalanceUrlWith(levels, samples, seed, ranks: null);

        public static string CombatBalanceUrlWith(
            IEnumerable<int>? levels,
            int? samples,
            int? seed,
            string? rank)
            => CombatBalanceUrlWith(levels, samples, seed, ranks: rank is null ? null : new[] { rank });

        public static string CombatBalanceUrlWith(
            IEnumerable<int>? levels,
            int? samples,
            int? seed,
            IEnumerable<string>? ranks)
        {
            var query = new List<string>();
            if (levels is not null)
            {
                query.AddRange(levels.Select(level => $"levels={level}"));
            }

            if (samples is not null)
            {
                query.Add($"samples={samples.Value}");
            }

            if (seed is not null)
            {
                query.Add($"seed={seed.Value}");
            }

            if (ranks is not null)
            {
                query.AddRange(ranks.Select(rank => $"ranks={Uri.EscapeDataString(rank)}"));
            }

            return query.Count == 0 ? AdminCombatBalance : $"{AdminCombatBalance}?{string.Join("&", query)}";
        }

        public static string GeneratedEnemyWithRank(string rank) => $"{GeneratedEnemy}?rank={Uri.EscapeDataString(rank)}";

        public static string GeneratedEnemyWithRankAndLevel(string rank, int level)
            => $"{GeneratedEnemy}?rank={Uri.EscapeDataString(rank)}&level={level}";

        public static string GeneratedItemWith(string characterClass, string rarity, string slot)
            => $"{GeneratedItem}?characterClass={Uri.EscapeDataString(characterClass)}"
               + $"&rarity={Uri.EscapeDataString(rarity)}&slot={Uri.EscapeDataString(slot)}";

        public static string GeneratedItemWithLevel(string characterClass, string rarity, string slot, int level)
            => $"{GeneratedItem}?characterClass={Uri.EscapeDataString(characterClass)}"
               + $"&rarity={Uri.EscapeDataString(rarity)}&slot={Uri.EscapeDataString(slot)}&level={level}";
    }

    public static class Timeouts
    {
        public static readonly TimeSpan Receive = TimeSpan.FromSeconds(2);
        public static readonly TimeSpan Negative = TimeSpan.FromMilliseconds(500);
    }
}
