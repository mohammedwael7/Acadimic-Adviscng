using AcademicAdvising.Application.Common.Results;

namespace AcademicAdvising.Application.Common.Messaging;

/// <summary>A use case that changes data. Controllers ask for this interface, never for the class.</summary>
public interface ICommandHandler<in TCommand, TResult>
{
    Task<Result<TResult>> HandleAsync(TCommand request, CancellationToken cancellationToken);
}

/// <summary>A use case that only reads.</summary>
public interface IQueryHandler<in TQuery, TResult>
{
    Task<Result<TResult>> HandleAsync(TQuery request, CancellationToken cancellationToken);
}
