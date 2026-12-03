var gatewayUrl = Environment.GetEnvironmentVariable("ZRNKO_GATEWAY_URL");
if (!string.IsNullOrWhiteSpace(gatewayUrl))
{
    tp.SetVariable("GatewayUrl", gatewayUrl.TrimEnd('/'));
}

tp.RegisterRetryStrategy("Eventual consistency", new RetryStrategyOptions<HttpResponseMessage>
{
    MaxRetryAttempts = 30,
    Delay = TimeSpan.FromSeconds(1),
    BackoffType = DelayBackoffType.Constant,
});
