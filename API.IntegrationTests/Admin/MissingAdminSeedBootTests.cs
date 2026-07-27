namespace BackBase.API.IntegrationTests.Admin;

using BackBase.API.IntegrationTests.Fixtures;

/// <summary>
/// Verifies the fail-fast contract: when no admin exists and no <c>AdminSeed</c> configuration
/// is supplied, booting the host must throw an <see cref="InvalidOperationException"/>.
/// This uses a dedicated factory with its own pristine container (NOT the shared integration
/// collection) so the missing-config scenario is reproduced through the real boot path.
/// </summary>
[Trait("Category", "Integration")]
public sealed class MissingAdminSeedBootTests : IClassFixture<MissingAdminSeedWebApplicationFactory>
{
    private readonly MissingAdminSeedWebApplicationFactory _factory;

    public MissingAdminSeedBootTests(MissingAdminSeedWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public void Boot_NoAdminAndNoAdminSeedConfig_ThrowsInvalidOperationException()
    {
        // Act — building the host triggers Program.cs startup, including SeedAdminAsync,
        // which must fail-fast because there is no admin and no AdminSeed config.
        var exception = Assert.ThrowsAny<Exception>(() => _factory.CreateClient());

        // Assert — the (possibly aggregated) failure surfaces an InvalidOperationException
        // whose message points at the missing AdminSeed configuration.
        var invalidOperation = FindInvalidOperationException(exception);

        Assert.NotNull(invalidOperation);
        Assert.Contains("AdminSeed", invalidOperation!.Message, StringComparison.OrdinalIgnoreCase);
    }

    private static InvalidOperationException? FindInvalidOperationException(Exception exception)
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current is InvalidOperationException invalidOperation &&
                invalidOperation.Message.Contains("AdminSeed", StringComparison.OrdinalIgnoreCase))
            {
                return invalidOperation;
            }
        }

        return null;
    }
}
