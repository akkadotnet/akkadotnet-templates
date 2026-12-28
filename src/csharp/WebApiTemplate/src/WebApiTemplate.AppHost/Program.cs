using Akka.Aspire.Hosting;

var builder = DistributedApplication.CreateBuilder(args);

var akka = builder.AddAkka("sample-cluster");

#if (UseAzureDiscovery)
var storage = builder.AddAzureStorage("azure-storage").RunAsEmulator();
var tables = storage.AddTables("akka-discovery");
akka.WithClustering(tables);
#else
var redis = builder.AddRedis("akka-discovery");
akka.WithClustering(redis);
#endif

builder.AddDotnetProject("app", "../WebApiTemplate.App/WebApiTemplate.App.csproj")
    .WithHttpEndpoint(name: "http")
    .WithHttpHealthCheck("/healthz/ready", endpointName: "http")
    .WithReplicas(3)
    .WithReference(akka);

builder.Build().Run();
