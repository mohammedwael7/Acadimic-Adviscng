using AcademicAdvising.Application.Common.Results;
using FluentValidation;

namespace AcademicAdvising.Application.Common.Messaging;

// These wrap every handler, so no use case can forget to check its input.

internal sealed class ValidatingCommandHandler<TCommand, TResult>(
    ICommandHandler<TCommand, TResult> inner, IEnumerable<IValidator<TCommand>> validators)
    : ICommandHandler<TCommand, TResult>
{
    public async Task<Result<TResult>> HandleAsync(TCommand request, CancellationToken cancellationToken) =>
        await InputCheck.RunAsync(validators, request, cancellationToken) is { } error
            ? error
            : await inner.HandleAsync(request, cancellationToken);
}

internal sealed class ValidatingQueryHandler<TQuery, TResult>(
    IQueryHandler<TQuery, TResult> inner, IEnumerable<IValidator<TQuery>> validators)
    : IQueryHandler<TQuery, TResult>
{
    public async Task<Result<TResult>> HandleAsync(TQuery request, CancellationToken cancellationToken) =>
        await InputCheck.RunAsync(validators, request, cancellationToken) is { } error
            ? error
            : await inner.HandleAsync(request, cancellationToken);
}

internal static class InputCheck
{
    public static async Task<Error?> RunAsync<T>(
        IEnumerable<IValidator<T>> validators, T request, CancellationToken cancellationToken)
    {
        var fields = new List<FieldError>();
        foreach (var validator in validators)
        {
            var result = await validator.ValidateAsync(request, cancellationToken);
            fields.AddRange(result.Errors.Select(e => new FieldError(JsonPath.Of(e.PropertyName), e.ErrorMessage)));
        }

        return fields.Count == 0 ? null : Error.Validation(fields);
    }
}
