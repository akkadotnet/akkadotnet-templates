open Akka.Actor
open Akka.Event
open Akka.Hosting
open Microsoft.Extensions.Hosting
open AkkaConsoleTemplate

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

    b.WithActors(fun sys reg  -> 
        let helloActor = sys.ActorOf(Props.Create<HelloActor>(fun () -> HelloActor()), "hello-actor")
        reg.Register<HelloActor>(helloActor)) |> ignore

    b.WithActors(fun sys reg resolver -> 
        let timerActorProps = resolver.Props<TimerActor>()
        let timerActor = sys.ActorOf(timerActorProps, "timer-actor")
        reg.Register<TimerActor>(timerActor)) |> ignore

) |> ignore

let host = builder.Build()
host.RunAsync().Wait()
