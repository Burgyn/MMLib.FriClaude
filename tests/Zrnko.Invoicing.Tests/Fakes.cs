using Zrnko.Contracts;
using Zrnko.Invoicing.Api.Data;
using Zrnko.Invoicing.Api.Domain;
using Zrnko.Invoicing.Api.Storage;
using Zrnko.ServiceDefaults.Messaging;

namespace Zrnko.Invoicing.Tests;

internal sealed class FakeInvoiceNumbers : IInvoiceNumberGenerator
{
    private int _sequence;

    public Task<string> NextAsync(int year, CancellationToken cancellationToken) =>
        Task.FromResult(InvoiceNumber.Format(year, Interlocked.Increment(ref _sequence)));
}

internal sealed class FakeInvoiceStorage : IInvoiceStorage
{
    public Dictionary<string, byte[]> Files { get; } = [];

    public Task SaveAsync(string blobName, byte[] pdf, CancellationToken cancellationToken)
    {
        Files[blobName] = pdf;
        return Task.CompletedTask;
    }

    public Task<Stream?> OpenAsync(string blobName, CancellationToken cancellationToken) =>
        Task.FromResult<Stream?>(Files.TryGetValue(blobName, out var pdf) ? new MemoryStream(pdf) : null);
}

internal sealed class FakeEventPublisher : IEventPublisher
{
    public List<(string Topic, IIntegrationEvent Event)> Published { get; } = [];

    public bool Fails { get; set; }

    public Task PublishAsync<TEvent>(string topic, TEvent @event, CancellationToken cancellationToken = default)
        where TEvent : IIntegrationEvent
    {
        if (Fails)
        {
            throw new InvalidOperationException("Service Bus is down.");
        }

        Published.Add((topic, @event));
        return Task.CompletedTask;
    }
}
