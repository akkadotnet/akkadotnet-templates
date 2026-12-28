using Akka.Hosting;
using Akka.Hosting.TestKit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using WebApiTemplate.App.Actors;
using WebApiTemplate.App.Configuration;
using WebApiTemplate.Domain;

namespace WebApiTemplate.App.Tests;

public sealed class CounterActorSpecs : TestKit
{
    public CounterActorSpecs(ITestOutputHelper output) : base(output: output)
    {
    }
    
    [Fact(DisplayName = "Counter actor applies commands in order before returning its value")]
    public async Task Should_ReturnUpdatedValue_When_CommandsAreProcessed()
    {
        // arrange (counter actor parent is already running)
        var counterActor = ActorRegistry.Get<CounterActor>();
        var counterId1 = "counterId";
        var counter1Messages = new IWithCounterId[]
        {
            new SetCounterCommand(counterId1, 3),
            new IncrementCounterCommand(counterId1, 10),
            new IncrementCounterCommand(counterId1, -5),
            new IncrementCounterCommand(counterId1, 2),
      
            new FetchCounter(counterId1)
        };

        // act

        foreach (var msg in counter1Messages)
        {
            counterActor.Tell(msg, TestActor);
        }

        // assert
        var counter = await FishForMessageAsync<Counter>(_ => true, TimeSpan.FromSeconds(5),
            cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(counterId1, counter.CounterId);
        Assert.Equal(3 + 10 - 5 + 2, counter.CurrentValue);
    }

    protected override void ConfigureServices(HostBuilderContext context, IServiceCollection services)
    {
        var settings = new AkkaSettings() { UseClustering = false };
        services.AddSingleton(settings);
        base.ConfigureServices(context, services);
    }

    protected override void ConfigureAkka(AkkaConfigurationBuilder builder, IServiceProvider provider)
    {
        builder.ConfigureCounterActors(provider).ConfigurePersistence(provider);
    }
}