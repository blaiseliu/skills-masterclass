using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using RealEstateAgents.Worker;

var builder = Host.CreateApplicationBuilder(args);

// Configure market scanner options
builder.Services.Configure<MarketScannerOptions>(options =>
{
    options.TargetMarkets = new[] { "Atlanta, GA", "Birmingham, AL" };
    options.ScanInterval = TimeSpan.FromHours(1);
    options.MaxPrice = 300000;
    options.MinBedrooms = 3;
});

// Register services
builder.Services.AddSingleton<IAlertQueue, InMemoryAlertQueue>();
builder.Services.AddSingleton<INotificationSender, LoggingNotificationSender>();

// Register background services
builder.Services.AddHostedService<MarketScannerService>();
builder.Services.AddHostedService<AlertService>();

var host = builder.Build();

host.Run();
