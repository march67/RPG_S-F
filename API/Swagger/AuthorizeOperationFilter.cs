namespace BackBase.API.Swagger;

using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

public sealed class AuthorizeOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var methodAttributes = context.MethodInfo.GetCustomAttributes(true);
        var classAttributes = context.MethodInfo.DeclaringType?.GetCustomAttributes(true) ?? [];

        if (methodAttributes.OfType<AllowAnonymousAttribute>().Any()
            || classAttributes.OfType<AllowAnonymousAttribute>().Any())
        {
            return;
        }

        var scheme = new OpenApiSecuritySchemeReference(SwaggerConstants.BearerScheme, null!);
        var requirement = new OpenApiSecurityRequirement
        {
            [scheme] = new List<string>()
        };

        operation.Security = [requirement];
    }
}
