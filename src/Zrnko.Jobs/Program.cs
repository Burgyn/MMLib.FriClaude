using Zrnko.Jobs;
using Zrnko.Jobs.Api;
using Zrnko.Jobs.Reports;
using Zrnko.Jobs.Traffic;

var builder = Host.CreateApplicationBuilder(args);

builder.AddServiceDefaults();
builder.AddAzureBlobServiceClient("blobs");

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.Configure<TrafficOptions>(builder.Configuration.GetSection(TrafficOptions.SectionName));
builder.Services.AddHttpClient<ZrnkoApiClient>(client =>
    client.BaseAddress = new Uri(builder.Configuration["Jobs:GatewayUrl"] ?? "https+http://gateway"));

builder.Services.AddSingleton<TrafficStats>();
builder.Services.AddTransient<ShopperSession>();
builder.Services.AddKeyedTransient<IJob, TrafficJob>("traffic");
builder.Services.AddKeyedTransient<IJob, DailyReportJob>("daily-report");

using var host = builder.Build();

var mode = args.FirstOrDefault(arg => !arg.StartsWith('-')) ?? builder.Configuration["Jobs:Mode"] ?? "traffic";
var job = host.Services.GetKeyedService<IJob>(mode)
          ?? throw new ArgumentException($"Unknown job '{mode}'. Use 'traffic' or 'daily-report'.");

await host.StartAsync();

using (JobsTelemetry.Source.StartActivity($"Job {mode}"))
{
    await job.RunAsync(host.Services.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping);
}

await host.StopAsync();
