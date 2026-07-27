using System.Diagnostics;
using System.Text.Json.Serialization;
using BackBase.API.Authorization;
using BackBase.API.ExceptionHandlers;
using BackBase.API.Swagger;
using BackBase.Application;
using BackBase.Application.Constants;
using BackBase.Infrastructure;
using BackBase.Infrastructure.Authentication;
using BackBase.Infrastructure.Chat;
using BackBase.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;

const string AllowedOriginsSectionName = "AllowedOrigins";

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "BackBase API", Version = "v1" });
    options.AddSecurityDefinition(SwaggerConstants.BearerScheme, new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter your JWT token"
    });
    options.OperationFilter<AuthorizeOperationFilter>();
});

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddSingleton<IAuthorizationHandler, MinimumRoleHandler>();
builder.Services.AddSingleton<IAuthorizationHandler, TesterAccessHandler>();

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
    {
        context.ProblemDetails.Instance ??= context.HttpContext.Request.Path;
        context.ProblemDetails.Extensions[GlobalExceptionHandler.TraceIdExtensionKey] = Activity.Current?.Id ?? context.HttpContext.TraceIdentifier;
    };
});

var allowedOrigins = builder.Configuration.GetSection(AllowedOriginsSectionName).Get<string[]>();
if ((allowedOrigins is null || allowedOrigins.Length == 0) && !builder.Environment.IsDevelopment())
{
    throw new InvalidOperationException($"{AllowedOriginsSectionName} must be configured in non-Development environments.");
}

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins(allowedOrigins ?? [])
            .AllowAnyMethod()
            .AllowAnyHeader()
            .AllowCredentials();
    });
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await dbContext.Database.MigrateAsync().ConfigureAwait(false);
}
await app.Services.SeedRolesAsync().ConfigureAwait(false);
await app.Services.SeedAdminAsync().ConfigureAwait(false);

app.UseExceptionHandler();

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHub<GameHub>(ChatConstants.HubPath);
app.MapGet("/health", () => Results.Ok("healthy")).AllowAnonymous().WithTags("Tools");

app.Run();

public partial class Program;
