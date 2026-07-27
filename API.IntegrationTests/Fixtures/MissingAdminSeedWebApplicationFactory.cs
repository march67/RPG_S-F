namespace BackBase.API.IntegrationTests.Fixtures;

using BackBase.Application.Interfaces;
using BackBase.Infrastructure.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Testcontainers.PostgreSql;

/// <summary>
/// A standalone factory with its OWN PostgreSQL container that intentionally does NOT
/// provide any <c>AdminSeed</c> configuration. The schema is migrated but no admin is
/// pre-seeded, so booting the host must fail-fast with an
/// <see cref="InvalidOperationException"/> from the admin seeding routine.
/// </summary>
public sealed class MissingAdminSeedWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private const string TestJwtSecret = "IntegrationTestSecretKeyThatIsAtLeast32Characters!";
    private const string TestJwtIssuer = "BackBase.IntegrationTests";
    private const string TestJwtAudience = "BackBase.IntegrationTests";
    private const string TestAccessTokenExpirationMinutes = "30";
    private const string TestRefreshTokenExpirationDays = "30";
    private const string TestAllowedOrigin = "http://localhost:3000";
    private const string PostgresImage = "postgres:17";
    private const string TestDatabaseName = "backbase_missing_admin_tests";
    private const string TestDatabaseUser = "test_user";
    private const string TestDatabasePassword = "test_password";
    private const int MinPasswordHashIterations = 1;

    // No WithName/WithReuse: this is an ephemeral, throwaway container distinct from the
    // shared integration container, with its own pristine schema and no seeded admin.
    private readonly PostgreSqlContainer _dbContainer = new PostgreSqlBuilder()
        .WithImage(PostgresImage)
        .WithDatabase(TestDatabaseName)
        .WithUsername(TestDatabaseUser)
        .WithPassword(TestDatabasePassword)
        .Build();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            RemoveService<DbContextOptions<AppDbContext>>(services);

            services.AddDbContext<AppDbContext>(options =>
                options.UseNpgsql(_dbContainer.GetConnectionString()));

            var googleTokenValidator = Substitute.For<IGoogleTokenValidator>();
            RemoveService<IGoogleTokenValidator>(services);
            services.AddSingleton(_ => googleTokenValidator);

            services.Configure<PasswordHasherOptions>(options =>
            {
                options.IterationCount = MinPasswordHashIterations;
            });
        });

        builder.UseSetting("JwtSettings:Secret", TestJwtSecret);
        builder.UseSetting("JwtSettings:Issuer", TestJwtIssuer);
        builder.UseSetting("JwtSettings:Audience", TestJwtAudience);
        builder.UseSetting("JwtSettings:AccessTokenExpirationMinutes", TestAccessTokenExpirationMinutes);
        builder.UseSetting("JwtSettings:RefreshTokenExpirationDays", TestRefreshTokenExpirationDays);
        builder.UseSetting("AllowedOrigins:0", TestAllowedOrigin);

        // Deliberately NOT setting AdminSeed:Email / AdminSeed:Password.
    }

    public async Task InitializeAsync()
    {
        await _dbContainer.StartAsync();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(_dbContainer.GetConnectionString())
            .Options;

        await using var dbContext = new AppDbContext(options);
        await dbContext.Database.MigrateAsync();
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await _dbContainer.DisposeAsync();
    }

    private static void RemoveService<T>(IServiceCollection services)
    {
        var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(T));
        if (descriptor is not null)
        {
            services.Remove(descriptor);
        }
    }
}
