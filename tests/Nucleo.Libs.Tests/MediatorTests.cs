using Microsoft.Extensions.DependencyInjection;
using Nucleo.Mediator;

namespace Nucleo.Libs.Tests;

public sealed record Somar(int A, int B) : IRequest<int>;
public sealed class SomarHandler : IRequestHandler<Somar, int>
{
    public Task<int> HandleAsync(Somar r, CancellationToken ct = default) => Task.FromResult(r.A + r.B);
}

public sealed record Registrar(string Texto) : IRequest<Unit>;
public sealed class RegistrarHandler(List<string> log) : IRequestHandler<Registrar, Unit>
{
    public Task<Unit> HandleAsync(Registrar r, CancellationToken ct = default) { log.Add("handler:" + r.Texto); return Unit.Task; }
}

public sealed record SemHandler : IRequest<int>;

public sealed class Externo<TReq, TRes>(List<string> log) : IPipelineBehavior<TReq, TRes> where TReq : IRequest<TRes>
{
    public async Task<TRes> HandleAsync(TReq r, RequestHandlerDelegate<TRes> next, CancellationToken ct)
    { log.Add("externo:antes"); var x = await next(); log.Add("externo:depois"); return x; }
}

public sealed class Interno<TReq, TRes>(List<string> log) : IPipelineBehavior<TReq, TRes> where TReq : IRequest<TRes>
{
    public async Task<TRes> HandleAsync(TReq r, RequestHandlerDelegate<TRes> next, CancellationToken ct)
    { log.Add("interno:antes"); var x = await next(); log.Add("interno:depois"); return x; }
}

public class MediatorTests
{
    private static (IMediator Mediator, List<string> Log) Criar(bool comPipeline = false)
    {
        var log = new List<string>();
        var services = new ServiceCollection().AddSingleton(log).AddNucleoMediator(typeof(MediatorTests).Assembly);
        if (comPipeline)
        {
            services.AddNucleoPipelineBehavior(typeof(Externo<,>));
            services.AddNucleoPipelineBehavior(typeof(Interno<,>));
        }
        var sp = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true }).CreateScope().ServiceProvider;
        return (sp.GetRequiredService<IMediator>(), log);
    }

    [Fact]
    public async Task Despacha_para_o_handler_registrado_pela_varredura()
    {
        var (mediator, _) = Criar();
        Assert.Equal(5, await mediator.SendAsync(new Somar(2, 3)));
        Assert.Equal(9, await mediator.SendAsync(new Somar(4, 5))); // segunda chamada usa o cache
    }

    [Fact]
    public async Task Comando_sem_retorno_usa_Unit()
    {
        var (mediator, log) = Criar();
        Assert.Equal(Unit.Value, await mediator.SendAsync(new Registrar("x")));
        Assert.Equal(["handler:x"], log);
    }

    [Fact]
    public async Task Pipeline_executa_na_ordem_de_registro()
    {
        var (mediator, log) = Criar(comPipeline: true);
        await mediator.SendAsync(new Registrar("y"));
        Assert.Equal(["externo:antes", "interno:antes", "handler:y", "interno:depois", "externo:depois"], log);
    }

    [Fact]
    public async Task Sem_handler_da_erro_claro()
    {
        var (mediator, _) = Criar();
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => mediator.SendAsync(new SemHandler()));
        Assert.Contains(nameof(SemHandler), ex.Message);
    }
}
