open Akka.Actor
open Akka.Event
open Akka.Hosting
open Akka.Streams
open Akka.Streams.Dsl
open Microsoft.Extensions.Hosting
open Microsoft.Extensions.DependencyInjection
open AkkaStreamsTemplate
open System
open System.Threading

// CreateApplicationBuilder registers console logging and reads appsettings.json
// (if one exists), like any other .NET app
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

completionTask |> Async.AwaitTask |> Async.RunSynchronously
