using Akka.Hosting;
using AkkaConsoleTemplate;
using Microsoft.Extensions.Hosting;

// CreateApplicationBuilder registers console logging and reads appsettings.json
// (if one exists), like any other .NET app
var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddAkka("MyActorSystem", (akka, serviceProvider) =>
{
    akka
        .ConfigureLoggers(setup =>
        {
            // Akka.NET's own filter: events below this level are never created
            setup.LogLevel = LogLevel.InfoLevel;

            // replace the default stdout logger with the ILoggerFactory bridge
            setup.ClearLoggers();
            setup.AddLoggerFactory();
        })
        .WithActors((system, registry, resolver) =>
        {
            var helloActor = system.ActorOf(Props.Create(() => new HelloActor()), "hello-actor");
            registry.Register<HelloActor>(helloActor);
        })
        .WithActors((system, registry, resolver) =>
        {
            var timerActorProps =
                resolver.Props<TimerActor>(); // uses Msft.Ext.DI to inject reference to helloActor
            var timerActor = system.ActorOf(timerActorProps, "timer-actor");
            registry.Register<TimerActor>(timerActor);
        });
});

var host = builder.Build();

await host.RunAsync();
