using System.Reflection;
using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Results;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace AcademicAdvising.Application.Tests.Common;

public sealed record Rename(string Name, IReadOnlyList<RenameLine> Lines);

public sealed record RenameLine(int CourseId);

public sealed record Find(int Id);

public sealed record Unchecked(int Id);

public sealed class CallCounter
{
    public int Calls { get; set; }
}

public sealed class RenameValidator : AbstractValidator<Rename>
{
    public RenameValidator()
    {
        RuleFor(r => r.Name).NotEmpty();
        RuleForEach(r => r.Lines).ChildRules(line => line.RuleFor(l => l.CourseId).GreaterThan(0));
    }
}

public sealed class FindValidator : AbstractValidator<Find>
{
    public FindValidator() => RuleFor(f => f.Id).GreaterThan(0);
}

public sealed class RenameHandler(CallCounter counter) : ICommandHandler<Rename, string>
{
    public Task<Result<string>> HandleAsync(Rename request, CancellationToken cancellationToken)
    {
        counter.Calls++;
        return Task.FromResult<Result<string>>(request.Name);
    }
}

public sealed class FindHandler(CallCounter counter) : IQueryHandler<Find, int>
{
    public Task<Result<int>> HandleAsync(Find request, CancellationToken cancellationToken)
    {
        counter.Calls++;
        return Task.FromResult<Result<int>>(request.Id);
    }
}

public sealed class UncheckedHandler : IQueryHandler<Unchecked, int>
{
    public Task<Result<int>> HandleAsync(Unchecked request, CancellationToken cancellationToken) =>
        Task.FromResult<Result<int>>(request.Id);
}

[Trait("Task", "T02.6")]
public sealed class HandlerPipelineTests : IDisposable
{
    private readonly ServiceProvider _services = new ServiceCollection()
        .AddApplication()
        .AddHandlersFrom(Assembly.GetExecutingAssembly())
        .AddSingleton<CallCounter>()
        .BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

    private readonly IServiceScope _scope;

    public HandlerPipelineTests() => _scope = _services.CreateScope();

    private int Calls => _services.GetRequiredService<CallCounter>().Calls;

    private Task<Result<TResult>> SendAsync<TRequest, TResult>(TRequest command) =>
        _scope.ServiceProvider.GetRequiredService<ICommandHandler<TRequest, TResult>>()
            .HandleAsync(command, TestContext.Current.CancellationToken);

    private Task<Result<TResult>> AskAsync<TRequest, TResult>(TRequest query) =>
        _scope.ServiceProvider.GetRequiredService<IQueryHandler<TRequest, TResult>>()
            .HandleAsync(query, TestContext.Current.CancellationToken);

    [Fact]
    public async Task A_valid_command_reaches_its_handler()
    {
        var result = await SendAsync<Rename, string>(new Rename("اسم", [new RenameLine(1)]));

        Assert.Equal("اسم", result.Value);
        Assert.Equal(1, Calls);
    }

    [Fact]
    public async Task An_invalid_command_stops_before_its_handler_and_names_every_field()
    {
        var result = await SendAsync<Rename, string>(new Rename("", [new RenameLine(1), new RenameLine(0)]));

        Assert.Equal(ErrorType.Validation, result.Error!.Type);
        Assert.Equal(["name", "lines[1].courseId"], result.Error.Fields.Select(f => f.Field));
        Assert.Equal(0, Calls);
    }

    [Fact]
    public async Task An_invalid_query_stops_before_its_handler()
    {
        var result = await AskAsync<Find, int>(new Find(0));

        Assert.Equal(ErrorType.Validation, result.Error!.Type);
        Assert.Equal(0, Calls);
    }

    [Fact]
    public async Task A_request_without_a_validator_goes_straight_through() =>
        Assert.Equal(5, (await AskAsync<Unchecked, int>(new Unchecked(5))).Value);

    [Fact]
    public async Task Validation_messages_are_in_arabic()
    {
        var result = await AskAsync<Find, int>(new Find(0));

        Assert.Contains(Assert.Single(result.Error!.Fields).Message, c => c is >= '\u0600' and <= '\u06FF');
    }

    [Fact]
    public void Two_handlers_for_one_request_are_refused() => Assert.Throws<InvalidOperationException>(
        () => new ServiceCollection().AddHandlersFrom(Assembly.GetExecutingAssembly())
            .AddHandlersFrom(Assembly.GetExecutingAssembly()));

    public void Dispose()
    {
        _scope.Dispose();
        _services.Dispose();
    }
}
