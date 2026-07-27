namespace BackBase.API.IntegrationTests.Chat;

using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Application.Constants;
using BackBase.Application.DTOs.Output;
using BackBase.Domain.Enums;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;

[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class GameHubTests : SignalRTestBase
{
    private const string TestMessage = "Hello, world!";
    private const string DefaultChannelId = "General";
    private const string AlternateChannelId = "France";

    public GameHubTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Connect_WithValidToken_Succeeds()
    {
        // Arrange
        var (accessToken, _) = await RegisterAndLoginAsync();
        var connection = CreateHubConnection(accessToken);

        // Act
        await connection.StartAsync();

        // Assert
        Assert.Equal(HubConnectionState.Connected, connection.State);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("this-is-not-a-valid-jwt-token")]
    public async Task Connect_WithInvalidOrMissingToken_Fails(string? token)
    {
        // Arrange
        var connection = CreateHubConnection(token);

        // Act & Assert
        await Assert.ThrowsAnyAsync<Exception>(() => connection.StartAsync());
        Assert.NotEqual(HubConnectionState.Connected, connection.State);
    }

    [Fact]
    public async Task SendMessage_AllChannelMembersReceiveIncludingSender()
    {
        // Arrange
        var (tokenA, _) = await RegisterAndLoginAsync();
        var (tokenB, characterNameB) = await RegisterAndLoginWithCharacterAsync("HeroB");

        var connectionA = CreateHubConnection(tokenA);
        var connectionB = CreateHubConnection(tokenB);

        await connectionA.StartAsync();
        await connectionB.StartAsync();

        var tcsA = CreateMessageCompletionSource<ChatMessageOutput>();
        var tcsB = CreateMessageCompletionSource<ChatMessageOutput>();
        connectionA.On<ChatMessageOutput>(ChatConstants.ReceiveMessageMethod, msg => tcsA.TrySetResult(msg));
        connectionB.On<ChatMessageOutput>(ChatConstants.ReceiveMessageMethod, msg => tcsB.TrySetResult(msg));

        await connectionA.InvokeAsync(ChannelConstants.JoinChannelMethod, ChannelType.Global, DefaultChannelId);
        await connectionB.InvokeAsync(ChannelConstants.JoinChannelMethod, ChannelType.Global, DefaultChannelId);

        // Act - User B sends a message
        await connectionB.InvokeAsync(ChatConstants.SendMessageMethod, ChannelType.Global, DefaultChannelId, TestMessage);

        // Assert - User A receives with correct payload
        var receivedByA = await tcsA.Task.WaitAsync(TestConstants.Timeouts.Receive);
        Assert.Equal(characterNameB, receivedByA.SenderName);
        Assert.Equal(TestMessage, receivedByA.Message);
        Assert.NotEqual(Guid.Empty, receivedByA.SenderUserId);
        Assert.True(receivedByA.SentAt <= DateTime.UtcNow);

        // Assert - User B also receives own message (echo)
        var receivedByB = await tcsB.Task.WaitAsync(TestConstants.Timeouts.Receive);
        Assert.Equal(characterNameB, receivedByB.SenderName);
        Assert.Equal(TestMessage, receivedByB.Message);
    }

    [Fact]
    public async Task UserOutsideChannel_DoesNotReceiveMessages()
    {
        // Arrange - 3 users: A (in channel, sender - needs character), B (never joined), C (joined then left)
        var (tokenA, _) = await RegisterAndLoginWithCharacterAsync("HeroA");
        var (tokenB, _) = await RegisterAndLoginAsync();
        var (tokenC, _) = await RegisterAndLoginAsync();

        var connectionA = CreateHubConnection(tokenA);
        var connectionB = CreateHubConnection(tokenB);
        var connectionC = CreateHubConnection(tokenC);

        await connectionA.StartAsync();
        await connectionB.StartAsync();
        await connectionC.StartAsync();

        // User A joins the channel
        await connectionA.InvokeAsync(ChannelConstants.JoinChannelMethod, ChannelType.Global, DefaultChannelId);

        // User B is connected but never joins the channel

        // User C joins then leaves the channel
        await connectionC.InvokeAsync(ChannelConstants.JoinChannelMethod, ChannelType.Global, DefaultChannelId);
        await connectionC.InvokeAsync(ChannelConstants.LeaveChannelMethod, ChannelType.Global, DefaultChannelId);

        var receivedByB = false;
        var receivedByC = false;
        connectionB.On<ChatMessageOutput>(ChatConstants.ReceiveMessageMethod, _ => receivedByB = true);
        connectionC.On<ChatMessageOutput>(ChatConstants.ReceiveMessageMethod, _ => receivedByC = true);

        // Act - User A sends a message
        await connectionA.InvokeAsync(ChatConstants.SendMessageMethod, ChannelType.Global, DefaultChannelId, TestMessage);

        // Assert - User B (never joined) does NOT receive
        await Task.Delay(TestConstants.Timeouts.Negative);
        Assert.False(receivedByB, "User not in group should not receive messages.");

        // Assert - User C (joined then left) does NOT receive
        Assert.False(receivedByC, "User who left the channel should not receive messages.");
    }

    public static IEnumerable<object[]> InvalidMessages => new List<object[]>
    {
        new object[] { "", ChatConstants.MessageEmpty },
        new object[] { new string('A', ChatConstants.MaxMessageLength + 1), ChatConstants.MessageTooLong }
    };

    [Theory]
    [MemberData(nameof(InvalidMessages))]
    public async Task SendMessage_InvalidMessage_ThrowsHubException(
        string message, string expectedErrorSubstring)
    {
        // Arrange - validation runs before character lookup, so no character is required
        var (accessToken, _) = await RegisterAndLoginAsync();
        var connection = CreateHubConnection(accessToken);

        await connection.StartAsync();
        await connection.InvokeAsync(ChannelConstants.JoinChannelMethod, ChannelType.Global, DefaultChannelId);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<HubException>(
            () => connection.InvokeAsync(ChatConstants.SendMessageMethod, ChannelType.Global, DefaultChannelId, message));

        Assert.Contains(expectedErrorSubstring, exception.Message);
    }

    [Fact]
    public async Task Disconnect_ThenReconnect_CanStillSendAndReceive()
    {
        // Arrange
        var (accessToken, characterName) = await RegisterAndLoginWithCharacterAsync("HeroA");
        var connection = CreateHubConnection(accessToken);

        await connection.StartAsync();
        await connection.InvokeAsync(ChannelConstants.JoinChannelMethod, ChannelType.Global, DefaultChannelId);
        await connection.StopAsync();

        Assert.Equal(HubConnectionState.Disconnected, connection.State);

        // Reconnect
        await connection.StartAsync();
        await connection.InvokeAsync(ChannelConstants.JoinChannelMethod, ChannelType.Global, DefaultChannelId);

        var tcs = CreateMessageCompletionSource<ChatMessageOutput>();
        connection.On<ChatMessageOutput>(ChatConstants.ReceiveMessageMethod, msg => tcs.TrySetResult(msg));

        // Act
        await connection.InvokeAsync(ChatConstants.SendMessageMethod, ChannelType.Global, DefaultChannelId, TestMessage);

        // Assert
        var received = await tcs.Task.WaitAsync(TestConstants.Timeouts.Receive);
        Assert.Equal(characterName, received.SenderName);
        Assert.Equal(TestMessage, received.Message);
    }

    [Fact]
    public async Task MultipleChannels_UsersInSameChannel_BothReceive()
    {
        // Arrange
        var (tokenA, _) = await RegisterAndLoginAsync();
        var (tokenB, characterNameB) = await RegisterAndLoginWithCharacterAsync("HeroB");

        var connectionA = CreateHubConnection(tokenA);
        var connectionB = CreateHubConnection(tokenB);

        await connectionA.StartAsync();
        await connectionB.StartAsync();

        // Both join AlternateChannelId
        await connectionA.InvokeAsync(ChannelConstants.JoinChannelMethod, ChannelType.Global, AlternateChannelId);
        await connectionB.InvokeAsync(ChannelConstants.JoinChannelMethod, ChannelType.Global, AlternateChannelId);

        var tcsA = CreateMessageCompletionSource<ChatMessageOutput>();
        var tcsB = CreateMessageCompletionSource<ChatMessageOutput>();
        connectionA.On<ChatMessageOutput>(ChatConstants.ReceiveMessageMethod, msg => tcsA.TrySetResult(msg));
        connectionB.On<ChatMessageOutput>(ChatConstants.ReceiveMessageMethod, msg => tcsB.TrySetResult(msg));

        // Act - User B sends to AlternateChannelId
        await connectionB.InvokeAsync(ChatConstants.SendMessageMethod, ChannelType.Global, AlternateChannelId, TestMessage);

        // Assert - Both should receive
        var receivedA = await tcsA.Task.WaitAsync(TestConstants.Timeouts.Receive);
        var receivedB = await tcsB.Task.WaitAsync(TestConstants.Timeouts.Receive);

        Assert.Equal(TestMessage, receivedA.Message);
        Assert.Equal(characterNameB, receivedA.SenderName);
        Assert.Equal(TestMessage, receivedB.Message);
        Assert.Equal(characterNameB, receivedB.SenderName);
    }

    [Fact]
    public async Task LeaveChannel_OnlyLeavesSpecifiedChannel()
    {
        // Arrange
        var (tokenA, _) = await RegisterAndLoginAsync();
        var (tokenB, characterNameB) = await RegisterAndLoginWithCharacterAsync("HeroB");

        var connectionA = CreateHubConnection(tokenA);
        var connectionB = CreateHubConnection(tokenB);

        await connectionA.StartAsync();
        await connectionB.StartAsync();

        // User A joins both DefaultChannelId and AlternateChannelId
        await connectionA.InvokeAsync(ChannelConstants.JoinChannelMethod, ChannelType.Global, DefaultChannelId);
        await connectionA.InvokeAsync(ChannelConstants.JoinChannelMethod, ChannelType.Global, AlternateChannelId);

        // User B joins AlternateChannelId to send a message there
        await connectionB.InvokeAsync(ChannelConstants.JoinChannelMethod, ChannelType.Global, AlternateChannelId);

        // User A leaves DefaultChannelId only
        await connectionA.InvokeAsync(ChannelConstants.LeaveChannelMethod, ChannelType.Global, DefaultChannelId);

        var tcs = CreateMessageCompletionSource<ChatMessageOutput>();
        connectionA.On<ChatMessageOutput>(ChatConstants.ReceiveMessageMethod, msg => tcs.TrySetResult(msg));

        // Act - User B sends to AlternateChannelId
        await connectionB.InvokeAsync(ChatConstants.SendMessageMethod, ChannelType.Global, AlternateChannelId, TestMessage);

        // Assert - User A should still receive on AlternateChannelId
        var received = await tcs.Task.WaitAsync(TestConstants.Timeouts.Receive);
        Assert.Equal(TestMessage, received.Message);
        Assert.Equal(characterNameB, received.SenderName);
    }
}
