# Akka.NET Web API

This solution uses .NET 10, ASP.NET Core, and Akka.Cluster Sharding. Start it from this directory with the [Aspire 17 CLI](https://aspire.dev/get-started/install-cli/) and a running container runtime.

```shell
aspire run
```

The Aspire dashboard lists the API endpoints. Open `/swagger/index.html` in the Development environment to try the counter API. Use `/healthz/live` and `/healthz/ready` to check liveness and cluster readiness.

The counter uses in-memory persistence. See the [template guide](https://github.com/akkadotnet/akkadotnet-templates/blob/dev/docs/WebApiTemplate.md) for discovery options, configuration, and container publishing.
