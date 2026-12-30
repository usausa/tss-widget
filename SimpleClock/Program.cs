using SimpleClock;

#pragma warning disable CA1852

Directory.SetCurrentDirectory(AppContext.BaseDirectory);

var host = Host.CreateDefaultBuilder(args)
    .UseWindowsService()
    .ConfigureServices((context, services) =>
    {
        var settings = context.Configuration.GetSection("Screen").Get<Settings>()!;
        services.AddSingleton(settings);

        services.AddHostedService<Worker>();
    })
    .Build();

await host.RunAsync().ConfigureAwait(false);
