# AkkaStreamsTemplate

This is a simple template designed to incorporate [Akka.NET](https://getakka.net/)'s [Akka.Streams APIs](https://getakka.net/articles/streams/introduction.html) into a local console template.

## Installation

Install the .NET 10 SDK and the `Akka.Templates` package from NuGet.

```shell
dotnet new install Akka.Templates
```

From there, you can use this template via the following command:

```
# For C#
dotnet new akka.streams -n "your-project-name"

# For F#
dotnet new akka.streams -n "your-project-name" -lang F#
```

## How It Works

This template uses [Akka.Hosting](https://getakka.net/articles/hosting/intro.html), as a best practice for managing the lifecycle of Akka.NET applications and for integrating with the Microsoft.Extensions ecosystem.

```csharp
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
```

`Host.CreateApplicationBuilder` registers the standard .NET console logger, and `ConfigureLoggers` with `AddLoggerFactory()` sends Akka.NET's logs through the host's `ILoggerFactory`. See [Logging with Microsoft.Extensions.Logging](https://getakka.net/articles/hosting/logging.html) for details.

However, the real guts of the application happens further down in `Program.cs` - where we use the `IServiceProvider` to resolve both the `ActorSystem` and the `IRequiredActor<TransformerActor>` in order to use both of those inputs inside our Akka.NET stream:

```csharp
var host = builder.Build();

var completionTask = host.RunAsync();

// grab the ActorSystem from the DI container
var system = host.Services.GetRequiredService<ActorSystem>();

// grab the ActorRef from the DI container - GetAsync waits until the
// WithActors delegate above has registered it, since the host starts asynchronously
IActorRef transformer = await host.Services.GetRequiredService<IRequiredActor<TransformerActor>>().GetAsync();
```

`host.RunAsync()` returns before Akka.Hosting has finished starting the `ActorSystem` and running the `WithActors` delegates. `IRequiredActor<T>.ActorRef` throws if the actor hasn't been registered yet, so the template uses `GetAsync()`, which waits for the registration.

The real guts of this application is, of course, [Akka.Streams](https://getakka.net/articles/streams/introduction.html):

<details open>
<summary><b>C# Implementation</b></summary>

```csharp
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
```
</details>

<details>
<summary><b>F# Implementation</b></summary>

```fsharp
let builder = Host.CreateApplicationBuilder()

builder.Services.AddAkka("MyActorSystem", fun b ->

    b.ConfigureLoggers(fun setup ->
        // Akka.NET's own filter: events below this level are never created
        setup.LogLevel <- LogLevel.InfoLevel

        // replace the default stdout logger with the ILoggerFactory bridge
        setup.ClearLoggers() |> ignore
        setup.AddLoggerFactory() |> ignore) |> ignore

    b.WithActors(fun sys reg resolver -> 
        let transformActorProps = resolver.Props<TransformActor>()
        let transformActor = sys.ActorOf(transformActorProps, "transform-actor")
        reg.Register<TransformActor>(transformActor)) |> ignore

) |> ignore

let host = builder.Build()
let completionTask = host.RunAsync()

let system = host.Services.GetRequiredService<ActorSystem>()

// GetAsync waits until the WithActors delegate above has registered the actor,
// since the host starts asynchronously
let transformer =
    host.Services.GetRequiredService<IRequiredActor<TransformActor>>().GetAsync()
    |> Async.AwaitTask |> Async.RunSynchronously

let transformTask number = 
                    let cts = new CancellationTokenSource(TimeSpan.FromSeconds(3.0))
                    transformer.Ask<string>(number.ToString(), cts.Token)                    

Source.From(seq {1..1000})
            .Where(fun i -> i % 2 = 0)
            .Select(fun i -> i.ToString())
            .Throttle(10, TimeSpan.FromSeconds(1.0), 10, ThrottleMode.Shaping)
            .SelectAsync(5, transformTask )
            .RunForeach((fun s -> printfn "%s" s), system)
            |> Async.AwaitTask |> Async.RunSynchronously

// example transform actor
type TransformActor() as this =
    inherit ReceiveActor()    

    do
        this.Receive<string> (fun (message:string)-> 
                                    let actor = this :> IInternalActor             
                                    actor.ActorContext.Sender.Tell (message.ToUpper())                                    
                                    )

```

</details>

This is a simple, finite stream that uses some of [Akka.Streams' built-in stages](https://getakka.net/articles/streams/builtinstages.html) to demonstrate asynchronous stream processing as well as [Akka.NET actor integration with Akka.Streams](https://getakka.net/articles/streams/integration.html).
