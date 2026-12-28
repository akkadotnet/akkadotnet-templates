# Akka.Cluster Web API Template

This template combines ASP.NET Core with Akka.Cluster Sharding. The Aspire AppHost runs three replicas of the API and provides the cluster discovery service for local development.

## Run locally

Install the .NET 10 SDK, the [Aspire 17 CLI](https://aspire.dev/get-started/install-cli/), and a container runtime such as Docker.

```shell
dotnet new install Akka.Templates
dotnet new akka.cluster.webapi -n ClusterApi
cd ClusterApi
aspire run
```

The default AppHost starts Redis. To use Azure Table Storage for discovery, generate the solution with `dotnet new akka.cluster.webapi -n ClusterApi --Discovery azure`. Aspire starts the Azurite emulator for that solution.

Use the Aspire dashboard to find the `app` endpoint. Open `/swagger/index.html` in the Development environment to exercise the API. The `/healthz/live` and `/healthz/ready` endpoints report liveness and cluster readiness.

## Configuration and persistence

ASP.NET Core loads `appsettings.json`, environment-specific settings, and environment variables. The AppHost supplies the cluster settings and the discovery connection string. The `AkkaSettings` section controls application settings such as the actor system name, cluster roles, and sharding options.

The sample counter uses an in-memory journal and snapshot store. To keep counter state across restarts, configure a durable journal and snapshot store in `ConfigurePersistence`. The `--Discovery` option selects how cluster nodes find one another.

## Build, test, and publish a container

Run these commands from the generated solution directory.

```shell
dotnet build -c Release
dotnet test -c Release --no-build
dotnet publish ./src/ClusterApi.App -c Release -t:PublishContainer
```

The publish command writes the API image to your local container runtime. To write an archive instead, pass `-p:ContainerArchiveOutputPath=./app.tar.gz`.
