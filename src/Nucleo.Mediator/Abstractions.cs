namespace Nucleo.Mediator;

/// <summary>Requisição (comando ou consulta) que produz um <typeparamref name="TResponse"/>.</summary>
public interface IRequest<out TResponse> { }

/// <summary>Resultado vazio, para comandos que não devolvem nada: <c>IRequest&lt;Unit&gt;</c>.</summary>
public readonly record struct Unit
{
    public static readonly Unit Value = default;
    public static Task<Unit> Task { get; } = System.Threading.Tasks.Task.FromResult(Value);
}

/// <summary>Trata uma requisição. Deve haver exatamente um handler por tipo de requisição.</summary>
public interface IRequestHandler<in TRequest, TResponse> where TRequest : IRequest<TResponse>
{
    Task<TResponse> HandleAsync(TRequest request, CancellationToken cancellationToken = default);
}

/// <summary>Próximo passo do pipeline (o próximo comportamento ou, no fim, o handler).</summary>
public delegate Task<TResponse> RequestHandlerDelegate<TResponse>();

/// <summary>
/// Comportamento que envolve a execução do handler (log, validação, transação, métricas...).
/// Executados na ordem em que foram registrados.
/// </summary>
public interface IPipelineBehavior<in TRequest, TResponse> where TRequest : IRequest<TResponse>
{
    Task<TResponse> HandleAsync(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken);
}

/// <summary>Despacha uma requisição para o handler registrado.</summary>
public interface IMediator
{
    Task<TResponse> SendAsync<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default);
}
