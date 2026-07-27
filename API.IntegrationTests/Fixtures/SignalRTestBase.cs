namespace BackBase.API.IntegrationTests.Fixtures;

using BackBase.Application.Constants;
using BackBase.Domain.Enums;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;

public abstract class SignalRTestBase : IntegrationTestBase
{
    private readonly List<HubConnection> _connections = [];

    protected SignalRTestBase(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    public override async Task DisposeAsync()
    {
        foreach (var connection in _connections)
        {
            if (connection.State != HubConnectionState.Disconnected)
            {
                await connection.StopAsync();
            }

            await connection.DisposeAsync();
        }

        _connections.Clear();
        await base.DisposeAsync();
    }

    protected HubConnection CreateHubConnection(string? accessToken = null)
    {
        var hubUrl = new Uri(Factory.Server.BaseAddress, ChatConstants.HubPath);

        var connection = new HubConnectionBuilder()
            .WithUrl(hubUrl, options =>
            {
                options.Transports = HttpTransportType.ServerSentEvents;
                options.HttpMessageHandlerFactory = _ => Factory.Server.CreateHandler();

                if (accessToken is not null)
                {
                    options.AccessTokenProvider = () => Task.FromResult<string?>(accessToken);
                }
            })
            .Build();

        _connections.Add(connection);
        return connection;
    }

    protected async Task<(string AccessToken, string Email)> RegisterAndLoginAsync()
    {
        var (_, email, accessToken, _) = await RegisterAndLoginUserAsync();
        return (accessToken, email);
    }

    protected async Task<(string AccessToken, string CharacterName)> RegisterAndLoginWithCharacterAsync(
        string namePrefix = "Hero",
        CharacterClass characterClass = CharacterClass.Warrior)
    {
        var (_, _, accessToken, _) = await RegisterAndLoginUserAsync();
        var client = CreateAuthenticatedClient(accessToken);
        var name = $"{namePrefix}{Guid.NewGuid().ToString("N")[..8]}";
        await CreateCharacterAsync(client, characterClass, name);
        return (accessToken, name);
    }

    protected static TaskCompletionSource<T> CreateMessageCompletionSource<T>()
    {
        return new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    protected static void ClearMessageHandlers(HubConnection connection, string methodName)
    {
        connection.Remove(methodName);
    }
}
