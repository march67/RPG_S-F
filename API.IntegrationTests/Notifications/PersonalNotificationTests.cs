namespace BackBase.API.IntegrationTests.Notifications;

using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Application.Constants;
using BackBase.Application.DTOs.Output;
using BackBase.Application.Interfaces;
using BackBase.Domain.Enums;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.SignalR.Client;

[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class PersonalNotificationTests : SignalRTestBase
{
    public PersonalNotificationTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task SendNotification_TargetReceivesCorrectPayload_OtherDoesNot()
    {
        // Arrange - 2 users, both connected
        var (userIdA, _, accessTokenA, _) = await RegisterAndLoginUserAsync();
        var (_, _, accessTokenB, _) = await RegisterAndLoginUserAsync();

        var connectionA = CreateHubConnection(accessTokenA);
        var connectionB = CreateHubConnection(accessTokenB);

        await connectionA.StartAsync();
        await connectionB.StartAsync();

        var tcsA = CreateMessageCompletionSource<NotificationOutput>();
        connectionA.On<NotificationOutput>(NotificationConstants.ReceiveNotificationMethod, msg => tcsA.TrySetResult(msg));

        var receivedByB = false;
        connectionB.On<NotificationOutput>(NotificationConstants.ReceiveNotificationMethod, _ => receivedByB = true);

        var referenceId = Guid.NewGuid();
        var occurredAt = DateTime.UtcNow;
        var notification = new NotificationOutput(
            NotificationType.ItemReceived,
            referenceId,
            3,
            occurredAt);

        // Act - send notification to User A
        using var scope = Factory.Services.CreateScope();
        var notificationService = scope.ServiceProvider.GetRequiredService<IPersonalNotificationService>();
        await notificationService.SendToUserAsync(userIdA, notification);

        // Assert - User A receives with ALL correct fields
        var received = await tcsA.Task.WaitAsync(TestConstants.Timeouts.Receive);
        Assert.Equal(NotificationType.ItemReceived, received.Type);
        Assert.Equal(referenceId, received.ReferenceId);
        Assert.Equal(3, received.Count);
        Assert.Equal(occurredAt, received.OccurredAt);

        // Assert - User B does NOT receive
        await Task.Delay(TestConstants.Timeouts.Negative);
        Assert.False(receivedByB, "User B should not receive a notification sent to User A.");
    }

    [Fact]
    public async Task SendNotification_UserNotConnected_NoError()
    {
        // Arrange
        var disconnectedUserId = Guid.NewGuid();
        var notification = new NotificationOutput(
            NotificationType.SystemMessage,
            null,
            null,
            DateTime.UtcNow);

        // Act & Assert - should not throw
        using var scope = Factory.Services.CreateScope();
        var notificationService = scope.ServiceProvider.GetRequiredService<IPersonalNotificationService>();
        await notificationService.SendToUserAsync(disconnectedUserId, notification);
    }
}
