using Microsoft.Extensions.DependencyInjection;
using Nucleo.Mediator;

namespace Nucleo.Libs.Tests;

public sealed record Add(int A, int B) : IRequest<int>;
public sealed class AddHandler : IRequestHandler<Add, int>
{
    public Task<int> HandleAsync(Add r, CancellationToken ct = default) => Task.FromResult(r.A + r.B);
}

public sealed record Record(string Text) : IRequest<Unit>;
public sealed class RecordHandler(List<string> log) : IRequestHandler<Record, Unit>
{
    public Task<Unit> HandleAsync(Record r, CancellationToken ct = default) { log.Add("handler:" + r.Text); return Unit.Task; }
}

public sealed record Ping(string Text) : IRequest;
public sealed class PingHandler(List<string> log) : IRequestHandler<Ping>
{
    public Task HandleAsync(Ping r, CancellationToken ct = default) { log.Add("ping:" + r.Text); return Task.CompletedTask; }
}

public sealed record WithoutHandler : IRequest<int>;

public sealed record OrderPlaced(int Id) : INotification;
public sealed class EmailOnOrderPlaced(List<string> log) : INotificationHandler<OrderPlaced>
{
    public Task HandleAsync(OrderPlaced n, CancellationToken ct = default) { lock (log) log.Add("email:" + n.Id); return Task.CompletedTask; }
}
public sealed class StockOnOrderPlaced(List<string> log) : INotificationHandler<OrderPlaced>
{
    public Task HandleAsync(OrderPlaced n, CancellationToken ct = default) { lock (log) log.Add("stock:" + n.Id); return Task.CompletedTask; }
}

public sealed record Unheard : INotification;

public sealed class Outer<TReq, TRes>(List<string> log) : IPipelineBehavior<TReq, TRes> where TReq : IRequest<TRes>
{
    public async Task<TRes> HandleAsync(TReq r, RequestHandlerDelegate<TRes> next, CancellationToken ct)
    { log.Add("outer:before"); var x = await next(); log.Add("outer:after"); return x; }
}

public sealed class Inner<TReq, TRes>(List<string> log) : IPipelineBehavior<TReq, TRes> where TReq : IRequest<TRes>
{
    public async Task<TRes> HandleAsync(TReq r, RequestHandlerDelegate<TRes> next, CancellationToken ct)
    { log.Add("inner:before"); var x = await next(); log.Add("inner:after"); return x; }
}

/// <summary>Closed behavior: applies only to <see cref="Add"/>.</summary>
public sealed class DoubleAddResult : IPipelineBehavior<Add, int>
{
    public async Task<int> HandleAsync(Add r, RequestHandlerDelegate<int> next, CancellationToken ct) => await next() * 2;
}

public class MediatorTests
{
    private static (IServiceProvider Services, List<string> Log) Create(Action<MediatorOptions>? configure = null)
    {
        var log = new List<string>();
        var services = new ServiceCollection().AddSingleton(log).AddNucleoMediator(o =>
        {
            o.RegisterServicesFromAssemblyContaining<MediatorTests>();
            configure?.Invoke(o);
        });
        var sp = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true })
            .CreateScope().ServiceProvider;
        return (sp, log);
    }

    [Fact]
    public async Task Sends_to_the_handler_found_by_scanning()
    {
        var mediator = Create().Services.GetRequiredService<IMediator>();
        Assert.Equal(5, await mediator.SendAsync(new Add(2, 3)));
        Assert.Equal(9, await mediator.SendAsync(new Add(4, 5))); // second call uses the cache
    }

    [Fact]
    public async Task Request_returning_Unit()
    {
        var (sp, log) = Create();
        Assert.Equal(Unit.Value, await sp.GetRequiredService<IMediator>().SendAsync(new Record("x")));
        Assert.Equal(["handler:x"], log);
    }

    [Fact]
    public async Task Request_without_response_uses_the_void_handler()
    {
        var (sp, log) = Create();
        await sp.GetRequiredService<ISender>().SendAsync(new Ping("p"));
        Assert.Equal(["ping:p"], log);
    }

    [Fact]
    public async Task Pipeline_runs_in_registration_order()
    {
        var (sp, log) = Create(o => o.AddBehavior(typeof(Outer<,>)).AddBehavior(typeof(Inner<,>)));
        await sp.GetRequiredService<IMediator>().SendAsync(new Record("y"));
        Assert.Equal(["outer:before", "inner:before", "handler:y", "inner:after", "outer:after"], log);
    }

    [Fact]
    public async Task Closed_behavior_applies_only_to_its_request()
    {
        var (sp, log) = Create(o => o.AddBehavior<DoubleAddResult>());
        var mediator = sp.GetRequiredService<IMediator>();
        Assert.Equal(10, await mediator.SendAsync(new Add(2, 3)));
        await mediator.SendAsync(new Record("z"));
        Assert.Equal(["handler:z"], log);
    }

    [Fact]
    public async Task Missing_handler_gives_a_clear_error()
    {
        var mediator = Create().Services.GetRequiredService<IMediator>();
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => mediator.SendAsync(new WithoutHandler()));
        Assert.Contains(nameof(WithoutHandler), ex.Message);
    }

    [Fact]
    public async Task Publish_runs_every_handler_in_order()
    {
        var (sp, log) = Create();
        await sp.GetRequiredService<IPublisher>().PublishAsync(new OrderPlaced(7));
        Assert.Equal(["email:7", "stock:7"], log);
    }

    [Fact]
    public async Task Publish_uses_the_runtime_type()
    {
        var (sp, log) = Create();
        INotification notification = new OrderPlaced(8);
        await sp.GetRequiredService<IMediator>().PublishAsync(notification);
        Assert.Equal(2, log.Count);
    }

    [Fact]
    public async Task Publish_without_handlers_does_nothing()
    {
        var mediator = Create().Services.GetRequiredService<IMediator>();
        await mediator.PublishAsync(new Unheard());
    }

    [Fact]
    public async Task Parallel_publisher_runs_every_handler()
    {
        var (sp, log) = Create(o => o.UseParallelNotifications());
        await sp.GetRequiredService<IMediator>().PublishAsync(new OrderPlaced(9));
        Assert.Equal(["email:9", "stock:9"], log.Order());
    }

    [Fact]
    public void Registering_twice_is_harmless()
    {
        var services = new ServiceCollection().AddSingleton(new List<string>())
            .AddNucleoMediator(typeof(MediatorTests).Assembly)
            .AddNucleoMediator(typeof(MediatorTests).Assembly);

        Assert.Single(services, d => d.ServiceType == typeof(IRequestHandler<Add, int>));
        Assert.Equal(2, services.Count(d => d.ServiceType == typeof(INotificationHandler<OrderPlaced>)));
    }

    [Fact]
    public void Mediator_interfaces_share_one_instance_per_scope()
    {
        var sp = Create().Services;
        Assert.Same(sp.GetRequiredService<IMediator>(), sp.GetRequiredService<ISender>());
        Assert.Same(sp.GetRequiredService<IMediator>(), sp.GetRequiredService<IPublisher>());
    }

    [Fact]
    public void Rejects_a_type_that_is_not_a_behavior()
        => Assert.Throws<ArgumentException>(() => new ServiceCollection().AddNucleoPipelineBehavior(typeof(AddHandler)));
}
