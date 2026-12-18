using System.ComponentModel.DataAnnotations;

namespace Nucleo.Mediator.Behaviors;

/// <summary>
/// Validates the request with its DataAnnotations attributes (<c>[Required]</c>, <c>[Range]</c>, ...) and
/// <see cref="IValidatableObject"/> before the handler runs. Throws <see cref="RequestValidationException"/>
/// with every error when it is invalid.
/// </summary>
/// <remarks>
/// Only the request's own properties are validated, not nested objects. In a positional record, target the
/// property: <c>record CreateUser([property: Required] string Name)</c>.
/// </remarks>
public sealed class DataAnnotationsValidationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    private readonly IServiceProvider _serviceProvider;

    /// <summary>Creates the behavior. <paramref name="serviceProvider"/> is passed to the <see cref="ValidationContext"/>.</summary>
    public DataAnnotationsValidationBehavior(IServiceProvider serviceProvider) => _serviceProvider = serviceProvider;

    /// <inheritdoc />
    public Task<TResponse> HandleAsync(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var results = new List<ValidationResult>();
        var context = new ValidationContext(request!, _serviceProvider, items: null);
        if (Validator.TryValidateObject(request!, context, results, validateAllProperties: true))
            return next();

        var errors = results.SelectMany(r =>
            (r.MemberNames.Any() ? r.MemberNames : [string.Empty])
            .Select(member => new RequestValidationError(member, r.ErrorMessage ?? "The value is invalid.")));

        throw new RequestValidationException(typeof(TRequest).Name, errors);
    }
}
