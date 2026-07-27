namespace BackBase.API.IntegrationTests.Helpers;

public sealed record ValidationErrorResponse(string Title, int Status, Dictionary<string, string[]> Errors);

public sealed record ErrorResponse(string Title, int Status, string Detail);

public sealed record ProblemDetailsResponse(
    string? Type,
    string Title,
    int Status,
    string? Detail,
    string? Instance,
    string? TraceId);

public sealed record ValidationProblemDetailsResponse(
    string? Type,
    string Title,
    int Status,
    string? Instance,
    string? TraceId,
    Dictionary<string, string[]> Errors);
