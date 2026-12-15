using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Nucleo.Mediator;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registra o <see cref="IMediator"/> (scoped) e todos os <see cref="IRequestHandler{TRequest,TResponse}"/>
    /// concretos encontrados nos assemblies informados.
    /// </summary>
    /// <example>services.AddNucleoMediator(typeof(CriarPedidoCommand).Assembly);</example>
    public static IServiceCollection AddNucleoMediator(this IServiceCollection services, params Assembly[] assemblies)
    {
        services.TryAddScoped<IMediator, Mediator>();

        var handlerInterface = typeof(IRequestHandler<,>);
        foreach (var type in assemblies.Distinct().SelectMany(TiposCarregaveis))
        {
            if (type is not { IsClass: true, IsAbstract: false } || type.IsGenericTypeDefinition) continue;

            foreach (var itf in type.GetInterfaces().Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == handlerInterface))
            {
                if (services.Any(d => d.ServiceType == itf))
                    throw new InvalidOperationException(
                        $"Mais de um handler para {itf.GenericTypeArguments[0].Name}: {type.FullName} e outro já registrado.");
                services.AddScoped(itf, type);
            }
        }
        return services;
    }

    /// <summary>
    /// Adiciona um comportamento de pipeline aberto (genérico), aplicado a todas as requisições.
    /// Ex.: services.AddNucleoPipelineBehavior(typeof(LogBehavior&lt;,&gt;)).
    /// </summary>
    public static IServiceCollection AddNucleoPipelineBehavior(this IServiceCollection services, Type openBehaviorType)
    {
        if (!openBehaviorType.IsGenericTypeDefinition ||
            !openBehaviorType.GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IPipelineBehavior<,>)))
            throw new ArgumentException("Informe um tipo genérico aberto que implemente IPipelineBehavior<,>.", nameof(openBehaviorType));

        services.AddScoped(typeof(IPipelineBehavior<,>), openBehaviorType);
        return services;
    }

    private static IEnumerable<Type> TiposCarregaveis(Assembly assembly)
    {
        try { return assembly.GetTypes(); }
        catch (ReflectionTypeLoadException ex) { return ex.Types.Where(t => t != null)!; }
    }
}
