# AkkaConsoleTemplate

This is a simple template designed to incorporate local [Akka.NET](https://getakka.net/) into a console application. The template supports both C# and F#.

## Installation

Install the .NET 10 SDK and the `Akka.Templates` package from NuGet.

```shell
dotnet new install Akka.Templates
```

From there, you can use this template via the following command:

```shell
# For C#
dotnet new akka.console -n "your-project-name"

# For F#
dotnet new akka.console -n "your-project-name" -lang F#
```

## How It Works

This template uses [Akka.Hosting](https://getakka.net/articles/hosting/intro.html), as a best practice for managing the lifecycle of Akka.NET applications and for integrating with the Microsoft.Extensions ecosystem.

<details open>
<summary><b>C# Implementation</b></summary>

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

// Example actor with dependency injection
public class TimerActor : ReceiveActor
{
    private readonly IActorRef _helloActor;

    public TimerActor(IRequiredActor<HelloActor> helloActor)
    {
        _helloActor = helloActor.ActorRef;
        Receive<string>(message =>
        {
            _helloActor.Tell(message);
        });
    }
}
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

    b.WithActors(fun sys reg  -> 
        let helloActor = sys.ActorOf(Props.Create<HelloActor>(fun () -> HelloActor()), "hello-actor")
        reg.Register<HelloActor>(helloActor)) |> ignore

    b.WithActors(fun sys reg resolver -> 
        let timerActorProps = resolver.Props<TimerActor>()
        let timerActor = sys.ActorOf(timerActorProps, "timer-actor")
        reg.Register<TimerActor>(timerActor)) |> ignore

) |> ignore

// Example actor with dependency injection
type TimerActor =
    inherit ReceiveActor
    [<DefaultValue>] val mutable timer: ITimerScheduler
    val mutable helloActor: IActorRef

    new(helloActor: IRequiredActor<HelloActor>) = 
        {helloActor = helloActor.ActorRef}
        then
            base.Receive<string>(fun message -> helloActor.ActorRef.Tell(message))        

    interface IWithTimers with 
        member this.Timers with get() = this.timer and set(value) = this.timer <- value

    override this.PreStart() =
        let timer = this :> IWithTimers
        timer.Timers.StartPeriodicTimer("key", "hello", System.TimeSpan.FromSeconds(1.0) )
```

</details>

Both implementations use `Host.CreateApplicationBuilder`, which registers the standard .NET console logger, and `ConfigureLoggers` with `AddLoggerFactory()` to send Akka.NET's logs through the host's `ILoggerFactory`. Your Akka.NET logs and your application's logs end up in the same place, formatted the same way, and filtered by the same `appsettings.json` settings. See [Logging with Microsoft.Extensions.Logging](https://getakka.net/articles/hosting/logging.html) for details.

In both implementations, the `TimerActor` depends on the `HelloActor`, demonstrating how to use the `DependencyResolver` (the `resolver` parameter) to inject a `IRequiredActor<HelloActor>` into the `TimerActor`'s constructor. Reading `IRequiredActor<HelloActor>.ActorRef` in the constructor is safe here because the `HelloActor` is registered by an earlier `WithActors` call, and Akka.Hosting runs `WithActors` delegates in order.

In a real-world scenario, you could just resolve the `HelloActor`'s `IActorRef` via a `registry.Get<HelloActor>` call, which would technically be simpler and cleaner - but we wanted to demonstrate how to use [`Akka.DependencyInjection`](https://getakka.net/articles/actors/dependency-injection.html) here.

## Additional Resources
- [Akka.Hosting Documentation](https://getakka.net/articles/hosting/intro.html)
- [Akka.NET Dependency Injection](https://getakka.net/articles/actors/dependency-injection.html)
- [Microsoft.Extensions.Hosting](https://docs.microsoft.com/en-us/dotnet/core/extensions/hosting)