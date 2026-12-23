namespace AcademicAdvising.Application.Common.Results;

/// <summary>
/// What a use case answers: a value or an expected error. "The course is full" is a normal answer, so it is
/// returned. Exceptions stay for what nobody expects.
/// </summary>
public sealed class Result<T>
{
    private readonly T? _value;

    private Result(T value) => _value = value;

    private Result(Error error) => Error = error;

    public Error? Error { get; }

    public bool IsSuccess => Error is null;

    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException($"The result failed with {Error!.Code}, so it has no value.");

    public static implicit operator Result<T>(T value) => new(value);

    public static implicit operator Result<T>(Error error) => new(error);
}
