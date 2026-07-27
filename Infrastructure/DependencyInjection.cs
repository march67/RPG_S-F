namespace BackBase.Infrastructure;

using BackBase.Application.Constants;
using BackBase.Application.Interfaces;
using BackBase.Domain.Interfaces;
using BackBase.Infrastructure.Authentication;
using BackBase.Infrastructure.Chat;
using BackBase.Infrastructure.Combat;
using BackBase.Infrastructure.Data;
using BackBase.Infrastructure.Data.Interceptors;
using BackBase.Infrastructure.Repositories;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<AuditableEntityInterceptor>();

        services.AddDbContext<AppDbContext>((sp, options) =>
        {
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection"));
            options.AddInterceptors(sp.GetRequiredService<AuditableEntityInterceptor>());
        });

        services.AddIdentityCore<ApplicationUser>(options =>
        {
            options.Password.RequireDigit = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireUppercase = true;
            options.Password.RequiredLength = 8;
            options.Password.RequireNonAlphanumeric = false;
            options.User.RequireUniqueEmail = true;
        })
        .AddRoles<IdentityRole<Guid>>()
        .AddEntityFrameworkStores<AppDbContext>()
        .AddDefaultTokenProviders();

        var jwtSettings = configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>()!;
        services.Configure<JwtSettings>(configuration.GetSection(JwtSettings.SectionName));

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = jwtSettings.CreateTokenValidationParameters();
                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        var accessToken = context.Request.Query["access_token"];
                        var path = context.HttpContext.Request.Path;

                        if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments(ChatConstants.HubPath))
                        {
                            context.Token = accessToken;
                        }

                        return Task.CompletedTask;
                    }
                };
            });

        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .Build());

        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IIdentityService, IdentityService>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IRevokedTokenRepository, RevokedTokenRepository>();
        services.AddScoped<ICharacterRepository, CharacterRepository>();
        services.AddScoped<IEnemyRepository, EnemyRepository>();
        services.AddScoped<IItemRepository, ItemRepository>();
        services.AddScoped<IGuildRepository, GuildRepository>();
        services.AddScoped<IAdminPlayerReadRepository, AdminPlayerReadRepository>();
        services.AddScoped<ILeaderboardReadRepository, LeaderboardReadRepository>();
        services.AddScoped<CombatLogRepository>();
        services.AddScoped<ICombatLogRepository>(sp => sp.GetRequiredService<CombatLogRepository>());
        services.AddScoped<ICombatLogReadRepository>(sp => sp.GetRequiredService<CombatLogRepository>());
        services.AddSingleton<IRandomSource, SystemRandomSource>();

        services.Configure<GoogleAuthSettings>(configuration.GetSection(GoogleAuthSettings.SectionName));
        services.AddScoped<IGoogleTokenValidator, GoogleTokenValidator>();

        services.Configure<AdminSeedSettings>(configuration.GetSection(AdminSeedSettings.SectionName));

        services.AddSignalR(options =>
        {
            options.AddFilter<HubExceptionFilter>();
        });
        services.AddScoped<IChatNotificationService, ChatNotificationService>();
        services.AddScoped<IPersonalNotificationService, PersonalNotificationService>();
        services.AddScoped<IChannelAuthorizationService, ChannelAuthorizationService>();

        return services;
    }
}
