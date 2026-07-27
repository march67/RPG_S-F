namespace BackBase.API.IntegrationTests.Guild;

using System.Net.Http.Json;
using BackBase.API.DTOs;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Application.Constants;
using BackBase.Application.DTOs.Output;
using BackBase.Domain.Enums;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;

[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class GuildChannelAuthorizationTests : SignalRTestBase
{
    private const string TestMessage = "hello guildies";

    public GuildChannelAuthorizationTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task GuildMember_CanJoinAndReceiveMessagesOnGuildChannel()
    {
        // Arrange — a member with a character so their name shows up on the message
        var (accessToken, characterName) = await RegisterAndLoginWithCharacterAsync("GldA");
        var httpClient = CreateAuthenticatedClient(accessToken);
        var guildName = GenerateUniqueGuildName("Chan");

        var createResponse = await httpClient.PostAsJsonAsync(
            TestConstants.Urls.GuildsBase,
            new CreateGuildRequestDto(guildName, null));
        createResponse.EnsureSuccessStatusCode();
        var guild = await createResponse.Content.ReadFromJsonAsync<GuildResponseDto>(JsonOptions);
        Assert.NotNull(guild);

        var channelId = guild.Id.ToString("D");

        var connection = CreateHubConnection(accessToken);
        await connection.StartAsync();

        var tcs = CreateMessageCompletionSource<ChatMessageOutput>();
        connection.On<ChatMessageOutput>(ChatConstants.ReceiveMessageMethod, msg => tcs.TrySetResult(msg));

        // Act — join and send
        await connection.InvokeAsync(ChannelConstants.JoinChannelMethod, ChannelType.Guild, channelId);
        await connection.InvokeAsync(ChatConstants.SendMessageMethod, ChannelType.Guild, channelId, TestMessage);

        // Assert
        var received = await tcs.Task.WaitAsync(TestConstants.Timeouts.Receive);
        Assert.Equal(characterName, received.SenderName);
        Assert.Equal(TestMessage, received.Message);
    }

    [Fact]
    public async Task NonMember_CannotJoinGuildChannel_HubExceptionThrown()
    {
        // Arrange — chief creates a guild
        var (chiefAccessToken, _) = await RegisterAndLoginAsync();
        var chiefHttpClient = CreateAuthenticatedClient(chiefAccessToken);
        var guildName = GenerateUniqueGuildName("NoJoin");

        var createResponse = await chiefHttpClient.PostAsJsonAsync(
            TestConstants.Urls.GuildsBase,
            new CreateGuildRequestDto(guildName, null));
        createResponse.EnsureSuccessStatusCode();
        var guild = await createResponse.Content.ReadFromJsonAsync<GuildResponseDto>(JsonOptions);
        Assert.NotNull(guild);

        var channelId = guild.Id.ToString("D");

        // Outsider tries to join
        var (outsiderAccessToken, _) = await RegisterAndLoginAsync();
        var outsiderConnection = CreateHubConnection(outsiderAccessToken);
        await outsiderConnection.StartAsync();

        // Act + Assert — JoinChannel throws
        await Assert.ThrowsAsync<HubException>(() =>
            outsiderConnection.InvokeAsync(ChannelConstants.JoinChannelMethod, ChannelType.Guild, channelId));
    }

    [Fact]
    public async Task NonMember_DoesNotReceiveMessagesFromGuildChannel()
    {
        // Arrange — member creates guild and joins channel; outsider stays out
        var (memberAccessToken, _) = await RegisterAndLoginWithCharacterAsync("GldB");
        var memberHttpClient = CreateAuthenticatedClient(memberAccessToken);
        var guildName = GenerateUniqueGuildName("NoRcv");

        var createResponse = await memberHttpClient.PostAsJsonAsync(
            TestConstants.Urls.GuildsBase,
            new CreateGuildRequestDto(guildName, null));
        createResponse.EnsureSuccessStatusCode();
        var guild = await createResponse.Content.ReadFromJsonAsync<GuildResponseDto>(JsonOptions);
        Assert.NotNull(guild);

        var channelId = guild.Id.ToString("D");

        var memberConnection = CreateHubConnection(memberAccessToken);
        await memberConnection.StartAsync();
        await memberConnection.InvokeAsync(ChannelConstants.JoinChannelMethod, ChannelType.Guild, channelId);

        // Outsider connects but cannot join the guild channel
        var (outsiderAccessToken, _) = await RegisterAndLoginAsync();
        var outsiderConnection = CreateHubConnection(outsiderAccessToken);
        await outsiderConnection.StartAsync();

        var receivedByOutsider = false;
        outsiderConnection.On<ChatMessageOutput>(ChatConstants.ReceiveMessageMethod, _ => receivedByOutsider = true);

        // The outsider's join attempt fails, so they're not in the group.
        await Assert.ThrowsAsync<HubException>(() =>
            outsiderConnection.InvokeAsync(ChannelConstants.JoinChannelMethod, ChannelType.Guild, channelId));

        // Act — member sends a message
        await memberConnection.InvokeAsync(ChatConstants.SendMessageMethod, ChannelType.Guild, channelId, TestMessage);

        // Assert — outsider does NOT receive
        await Task.Delay(TestConstants.Timeouts.Negative);
        Assert.False(receivedByOutsider, "Non-member should not receive messages from guild channel.");
    }

    [Fact]
    public async Task NonMember_CannotSendMessageToGuildChannel_HubExceptionThrown()
    {
        // Arrange — member creates a guild
        var (memberAccessToken, _) = await RegisterAndLoginAsync();
        var memberHttpClient = CreateAuthenticatedClient(memberAccessToken);
        var guildName = GenerateUniqueGuildName("NoSnd");

        var createResponse = await memberHttpClient.PostAsJsonAsync(
            TestConstants.Urls.GuildsBase,
            new CreateGuildRequestDto(guildName, null));
        createResponse.EnsureSuccessStatusCode();
        var guild = await createResponse.Content.ReadFromJsonAsync<GuildResponseDto>(JsonOptions);
        Assert.NotNull(guild);

        var channelId = guild.Id.ToString("D");

        // Outsider tries to send
        var (outsiderAccessToken, _) = await RegisterAndLoginWithCharacterAsync("Out");
        var outsiderConnection = CreateHubConnection(outsiderAccessToken);
        await outsiderConnection.StartAsync();

        // Act + Assert — SendMessage rejects when unauthorized on the channel
        await Assert.ThrowsAsync<HubException>(() =>
            outsiderConnection.InvokeAsync(ChatConstants.SendMessageMethod, ChannelType.Guild, channelId, TestMessage));
    }

    [Fact]
    public async Task InvalidChannelId_NonGuidRejectedByAuthorization()
    {
        // Arrange — any authenticated user attempts to join guild channel with a bogus channelId
        var (accessToken, _) = await RegisterAndLoginAsync();
        var connection = CreateHubConnection(accessToken);
        await connection.StartAsync();

        // Act + Assert — non-Guid channelId fails the guild membership check → HubException
        await Assert.ThrowsAsync<HubException>(() =>
            connection.InvokeAsync(ChannelConstants.JoinChannelMethod, ChannelType.Guild, "not-a-guid"));
    }

    // Guild name max length = 30. Short prefix + 8 hex chars keeps total <= 30.
    private static string GenerateUniqueGuildName(string prefix)
    {
        var trimmed = prefix.Length > 20 ? prefix[..20] : prefix;
        return $"{trimmed}{Guid.NewGuid().ToString("N")[..8]}";
    }
}
