using FluentValidation;

namespace Nucleo.Mediator.FluentValidation;

/// <summary>
/// Runs every <see cref="IValidator{T}"/> registered for the request before its handler and throws
/// <see cref="RequestValidationException"/> with all failures when any of them fails.
/// Requests without validators pass straight through.
/// </summary>
public sealed class FluentValidationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    private readonly IValidator<TRequest>[] _validators;

    /// <summary>Creates the behavior over the validators registered for <typeparamref name="TRequest"/>.</summary>
    public FluentValidationBehavior(IEnumerable<IValidator<TRequest>> validators) => _validators = validators.ToArray();

    /// <inheritdoc />
    public async Task<TResponse> HandleAsync(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        if (_validators.Length == 0)
            return await next().ConfigureAwait(false);

        var context = new ValidationContext<TRequest>(request);
        var errors = new List<RequestValidationError>();
        foreach (var validator in _validators)
        {
            var result = await validator.ValidateAsync(context, cancellationToken).ConfigureAwait(false);
            errors.AddRange(result.Errors.Select(f => new RequestValidationError(f.PropertyName, f.ErrorMessage)));
        }

        if (errors.Count > 0)
            throw new RequestValidationException(typeof(TRequest).Name, errors);

        return await next().ConfigureAwait(false);
    }
}
