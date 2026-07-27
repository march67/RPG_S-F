namespace BackBase.API.IntegrationTests.Fixtures;

using BackBase.Application.Interfaces;
using BackBase.Domain.Interfaces;
using BackBase.Infrastructure.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Testcontainers.PostgreSql;

public sealed class CustomWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    internal const string TestJwtSecret = "IntegrationTestSecretKeyThatIsAtLeast32Characters!";
    internal const string TestJwtIssuer = "BackBase.IntegrationTests";
    internal const string TestJwtAudience = "BackBase.IntegrationTests";
    internal const string TestAdminEmail = "admin@integration.test";
    internal const string TestAdminPassword = "AdminTest123!";
    private const string TestAccessTokenExpirationMinutes = "30";
    private const string TestRefreshTokenExpirationDays = "30";
    private const string TestAllowedOrigin = "http://localhost:3000";
    private const string PostgresImage = "postgres:17";
    private const string TestDatabaseName = "backbase_integration_tests";
    private const string TestDatabaseUser = "test_user";
    private const string TestDatabasePassword = "test_password";
    private const string TestContainerName = "backm2i-integration-tests";
    private const string ResetSchemaSql = "DROP SCHEMA public CASCADE; CREATE SCHEMA public;";
    private const int MinPasswordHashIterations = 1;

    // Process-wide deterministic-RNG hook. Tests in the (sequential) "Integration" collection can
    // install an override for the duration of a single call and must reset it afterwards.
    internal SwitchableRandomSource RandomSource { get; } = new();

    private readonly PostgreSqlContainer _dbContainer = new PostgreSqlBuilder()
        .WithImage(PostgresImage)
        .WithDatabase(TestDatabaseName)
        .WithUsername(TestDatabaseUser)
        .WithPassword(TestDatabasePassword)
        .WithName(TestContainerName)
        // Requires testcontainers.reuse.enable=true in ~/.testcontainers.properties
        .WithReuse(true)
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

            // Swap the real SystemRandomSource for a switchable one so individual tests can pin RNG
            // deterministically (loot drops, rarity). It delegates to the real source by default.
            RemoveService<IRandomSource>(services);
            services.AddSingleton<IRandomSource>(RandomSource);

            // Minimize hashing cost for test speed only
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
        builder.UseSetting("AdminSeed:Email", TestAdminEmail);
        builder.UseSetting("AdminSeed:Password", TestAdminPassword);
    }

    public async Task InitializeAsync()
    {
        await _dbContainer.StartAsync();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(_dbContainer.GetConnectionString())
            .Options;

        await using var dbContext = new AppDbContext(options);

        await dbContext.Database.ExecuteSqlRawAsync(ResetSchemaSql);
        await dbContext.Database.MigrateAsync();
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        // With WithReuse(true), DisposeAsync will NOT stop the container.
        // The container stays running for reuse across test runs.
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
