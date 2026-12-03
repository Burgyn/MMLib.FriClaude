namespace Zrnko.Orders.Api.Clients;

public sealed class ServiceUnavailableException(string service, Exception innerException)
    : Exception($"Service '{service}' is unavailable.", innerException)
{
    public string Service { get; } = service;
}
