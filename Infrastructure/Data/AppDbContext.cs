namespace BackBase.Infrastructure.Data;

using BackBase.Domain.Entities;
using BackBase.Infrastructure.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

public sealed class AppDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>
{
    public DbSet<RevokedToken> RevokedTokens => Set<RevokedToken>();
    public DbSet<Character> Characters => Set<Character>();
    public DbSet<Enemy> Enemies => Set<Enemy>();
    public DbSet<Item> Items => Set<Item>();
    public DbSet<Quest> Quests => Set<Quest>();
    public DbSet<CombatLog> CombatLogs => Set<CombatLog>();
    public DbSet<Guild> Guilds => Set<Guild>();
    public DbSet<GuildMembership> GuildMemberships => Set<GuildMembership>();

    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
