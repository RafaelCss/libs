using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;

namespace Nucleo.Mediator;

/// <summary>
/// Implementação padrão. Resolve o handler e os comportamentos no escopo do <see cref="IServiceProvider"/>
/// recebido. O tipo concreto da requisição é resolvido uma vez por tipo e guardado em cache
/// (sem reflection a cada chamada).
/// </summary>
public sealed class Mediator : IMediator
{
    private static readonly ConcurrentDictionary<Type, object> Wrappers = new();
    private readonly IServiceProvider _serviceProvider;

    public Mediator(IServiceProvider serviceProvider) => _serviceProvider = serviceProvider;

    public Task<TResponse> SendAsync<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var wrapper = (RequestWrapper<TResponse>)Wrappers.GetOrAdd(request.GetType(),
            static t => Activator.CreateInstance(typeof(RequestWrapperImpl<,>).MakeGenericType(t, typeof(TResponse)))!);

        return wrapper.HandleAsync(request, _serviceProvider, cancellationToken);
    }

    private abstract class RequestWrapper<TResponse>
    {
        public abstract Task<TResponse> HandleAsync(IRequest<TResponse> request, IServiceProvider sp, CancellationToken ct);
    }

    private sealed class RequestWrapperImpl<TRequest, TResponse> : RequestWrapper<TResponse>
        where TRequest : IRequest<TResponse>
    {
        public override Task<TResponse> HandleAsync(IRequest<TResponse> request, IServiceProvider sp, CancellationToken ct)
        {
            var typed = (TRequest)request;
            var handler = sp.GetService<IRequestHandler<TRequest, TResponse>>()
                ?? throw new InvalidOperationException(
                    $"Nenhum handler registrado para {typeof(TRequest).Name}. " +
                    $"Registre um IRequestHandler<{typeof(TRequest).Name}, {typeof(TResponse).Name}> " +
                    "ou use services.AddNucleoMediator(assembly).");

            RequestHandlerDelegate<TResponse> next = () => handler.HandleAsync(typed, ct);

            // Monta o pipeline de trás para frente: o primeiro registrado é o mais externo.
            var behaviors = sp.GetServices<IPipelineBehavior<TRequest, TResponse>>().Reverse();
            foreach (var behavior in behaviors)
            {
                var proximo = next;
                next = () => behavior.HandleAsync(typed, proximo, ct);
            }

            return next();
        }
    }
}
