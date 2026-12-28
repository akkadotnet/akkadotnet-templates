using Akka.Hosting;
using Akka.Streams;
using AkkaStreamsTemplate;
using Microsoft.Extensions.DependencyInjection;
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
            var transformerActor = system.ActorOf(Props.Create(() => new TransformerActor()), "transformer");
            registry.Register<TransformerActor>(transformerActor);
        });
});

var host = builder.Build();

var completionTask = host.RunAsync();

// grab the ActorSystem from the DI container
var system = host.Services.GetRequiredService<ActorSystem>();

// grab the ActorRef from the DI container - GetAsync waits until the
// WithActors delegate above has registered it, since the host starts asynchronously
IActorRef transformer = await host.Services.GetRequiredService<IRequiredActor<TransformerActor>>().GetAsync();

// create a stream that iterates over the even numbers from 1 to 1000
await Source.From(Enumerable.Range(1, 1000))
    .Where(i => i % 2 == 0) // even numbers only
    .Select(i => i.ToString()) // convert to string
    .Throttle(10, TimeSpan.FromSeconds(1), 10, ThrottleMode.Shaping) // throttle stream to 10 elements per second
    .SelectAsync(5, async str => // invoke actor, up to 5 times in parallel, to convert string
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(3));
        return await transformer.Ask<string>(str, cts.Token);
    })
    .RunForeach(Console.WriteLine, system); // write all output to console

await completionTask; // wait for the host to shut down
