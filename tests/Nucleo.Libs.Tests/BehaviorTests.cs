using System.ComponentModel.DataAnnotations;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Nucleo.Mediator;
using Nucleo.Mediator.Behaviors;
using Nucleo.Mediator.FluentValidation;

namespace Nucleo.Libs.Tests;

public sealed record CreateUser([property: Required] string? Name, [property: Range(18, 130)] int Age) : IRequest<string>;
public sealed class CreateUserHandler : IRequestHandler<CreateUser, string>
{
    public Task<string> HandleAsync(CreateUser r, CancellationToken ct = default) => Task.FromResult("created:" + r.Name);
}
public sealed class CreateUserValidator : AbstractValidator<CreateUser>
{
    public CreateUserValidator()
    {
        RuleFor(x => x.Name).NotEmpty();
        RuleFor(x => x.Age).GreaterThanOrEqualTo(18);
    }
}

public sealed record Fail : IRequest<int>;
public sealed class FailHandler : IRequestHandler<Fail, int>
{
    public Task<int> HandleAsync(Fail r, CancellationToken ct = default) => throw new InvalidOperationException("boom");
}

/// <summary>Captures log entries in memory.</summary>
public sealed class ListLoggerProvider : ILoggerProvider
{
    public List<(LogLevel Level, string Message, Exception? Exception)> Entries { get; } = [];
    public ILogger CreateLogger(string categoryName) => new ListLogger(this);
    public void Dispose() { }

    private sealed class ListLogger(ListLoggerProvider provider) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel level, EventId id, TState state, Exception? ex, Func<TState, Exception?, string> formatter)
        {
            lock (provider.Entries) provider.Entries.Add((level, formatter(state, ex), ex));
        }
    }
}

public class BehaviorTests
{
    private static IMediator Create(Action<IServiceCollection> configure, ListLoggerProvider? logs = null)
    {
        var services = new ServiceCollection()
            .AddLogging(b => { b.ClearProviders(); b.SetMinimumLevel(LogLevel.Trace); if (logs is not null) b.AddProvider(logs); })
            .AddSingleton(new List<string>())
            .AddNucleoMediator(typeof(BehaviorTests).Assembly);
        configure(services);
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true })
            .CreateScope().ServiceProvider.GetRequiredService<IMediator>();
    }

    [Fact]
    public async Task DataAnnotations_rejects_an_invalid_request_with_every_error()
    {
        var mediator = Create(s => s.AddNucleoDataAnnotationsValidation());
        var ex = await Assert.ThrowsAsync<RequestValidationException>(() => mediator.SendAsync(new CreateUser(null, 10)));

        Assert.Equal(nameof(CreateUser), ex.RequestName);
        Assert.Equal(["Age", "Name"], ex.Errors.Keys.Order());
    }

    [Fact]
    public async Task DataAnnotations_lets_a_valid_request_through()
    {
        var mediator = Create(s => s.AddNucleoDataAnnotationsValidation());
        Assert.Equal("created:Ana", await mediator.SendAsync(new CreateUser("Ana", 30)));
    }

    [Fact]
    public async Task FluentValidation_rejects_an_invalid_request()
    {
        var mediator = Create(s => s.AddNucleoFluentValidation(typeof(BehaviorTests).Assembly));
        var ex = await Assert.ThrowsAsync<RequestValidationException>(() => mediator.SendAsync(new CreateUser("", 10)));
        Assert.Equal(["Age", "Name"], ex.Errors.Keys.Order());
    }

    [Fact]
    public async Task FluentValidation_ignores_requests_without_validators()
    {
        var mediator = Create(s => s.AddNucleoFluentValidation(typeof(BehaviorTests).Assembly));
        Assert.Equal(3, await mediator.SendAsync(new Add(1, 2)));
    }

    [Fact]
    public async Task Logging_records_success_and_failure()
    {
        var logs = new ListLoggerProvider();
        var mediator = Create(s => s.AddNucleoLoggingBehavior(o => o.SuccessLevel = LogLevel.Information), logs);

        await mediator.SendAsync(new Add(1, 1));
        await Assert.ThrowsAsync<InvalidOperationException>(() => mediator.SendAsync(new Fail()));

        Assert.Contains(logs.Entries, e => e.Level == LogLevel.Information && e.Message.StartsWith("Request Add handled"));
        Assert.Contains(logs.Entries, e => e.Level == LogLevel.Error && e.Exception is InvalidOperationException);
    }

    [Fact]
    public async Task Logging_wraps_validation_when_registered_first()
    {
        var logs = new ListLoggerProvider();
        var mediator = Create(s => s.AddNucleoLoggingBehavior().AddNucleoDataAnnotationsValidation(), logs);

        await Assert.ThrowsAsync<RequestValidationException>(() => mediator.SendAsync(new CreateUser(null, 30)));
        Assert.Contains(logs.Entries, e => e.Level == LogLevel.Information && e.Message.Contains("rejected by validation: Name"));
    }
}
