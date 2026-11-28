using System.Diagnostics;
using System.Text.Json;
using YourSolution.BuildingBlocks.Messaging;
using YourSolution.Orders.Application.Abstractions;
using YourSolution.Orders.Contracts;

namespace YourSolution.Orders.Infrastructure.Persistence.Outbox;

internal sealed class OutboxWriter(OrdersDbContext dbContext) : IIntegrationEventOutbox
{
    public void Enqueue<TIntegrationEvent>(TIntegrationEvent integrationEvent)
        where TIntegrationEvent : IntegrationEvent
    {
        var message = OutboxMessage.Create(
            integrationEvent.EventType,
            JsonSerializer.Serialize(integrationEvent),
            integrationEvent.OccurredAt,
            Activity.Current?.Id,
            Activity.Current?.TraceStateString);

        dbContext.OutboxMessages.Add(message);
    }
}
