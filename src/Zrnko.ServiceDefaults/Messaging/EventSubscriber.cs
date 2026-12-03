using System.Text.Json;
using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Zrnko.Contracts;

namespace Zrnko.ServiceDefaults.Messaging;

internal sealed record EventSubscription(string Topic, string Subscription);

internal sealed partial class EventSubscriber<TEvent>(
    ServiceBusClient client,
    IServiceScopeFactory scopeFactory,
    EventSubscription subscription,
    ILogger<EventSubscriber<TEvent>> logger) : BackgroundService
    where TEvent : IIntegrationEvent
{
    private ServiceBusProcessor? _processor;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _processor = client.CreateProcessor(subscription.Topic, subscription.Subscription, new ServiceBusProcessorOptions
        {
            AutoCompleteMessages = false,
            MaxConcurrentCalls = 4,
        });
        _processor.ProcessMessageAsync += ProcessMessageAsync;
        _processor.ProcessErrorAsync += ProcessErrorAsync;

        await _processor.StartProcessingAsync(stoppingToken);
        LogSubscribed(typeof(TEvent).Name, subscription.Topic, subscription.Subscription);
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_processor is not null)
        {
            await _processor.StopProcessingAsync(cancellationToken);
            await _processor.DisposeAsync();
        }

        await base.StopAsync(cancellationToken);
    }

    private async Task ProcessMessageAsync(ProcessMessageEventArgs args)
    {
        TEvent @event;
        try
        {
            @event = EventSerializer.Deserialize<TEvent>(args.Message.Body);
        }
        catch (JsonException exception)
        {
            LogInvalidMessage(exception, args.Message.MessageId);
            await args.DeadLetterMessageAsync(args.Message, "InvalidPayload", exception.Message, args.CancellationToken);
            return;
        }

        await using var scope = scopeFactory.CreateAsyncScope();
        var handler = scope.ServiceProvider.GetRequiredService<IEventHandler<TEvent>>();

        try
        {
            await handler.HandleAsync(@event, args.CancellationToken);
            await args.CompleteMessageAsync(args.Message, args.CancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogHandlingFailed(exception, typeof(TEvent).Name, @event.EventId, args.Message.DeliveryCount);
            await args.AbandonMessageAsync(args.Message, cancellationToken: args.CancellationToken);
        }
    }

    private Task ProcessErrorAsync(ProcessErrorEventArgs args)
    {
        LogProcessorError(args.Exception, args.EntityPath, args.ErrorSource.ToString());
        return Task.CompletedTask;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Subscribed to {EventType} on {Topic}/{Subscription}")]
    private partial void LogSubscribed(string eventType, string topic, string subscription);

    [LoggerMessage(Level = LogLevel.Error, Message = "Handling {EventType} {EventId} failed (delivery {DeliveryCount})")]
    private partial void LogHandlingFailed(Exception exception, string eventType, Guid eventId, int deliveryCount);

    [LoggerMessage(Level = LogLevel.Error, Message = "Message {MessageId} has invalid payload and was dead-lettered")]
    private partial void LogInvalidMessage(Exception exception, string messageId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Service Bus processor error on {EntityPath} ({ErrorSource})")]
    private partial void LogProcessorError(Exception exception, string entityPath, string errorSource);
}
