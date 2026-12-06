using System.Diagnostics;

namespace ExamSession.Domain.Common;

/// <summary>The outcome of an operation that can fail in an expected way: a value or an error, never both.</summary>
public abstract record Result<T, TError>
{
    private Result() { }

    public sealed record Ok(T Value) : Result<T, TError>;
    public sealed record Error(TError Reason) : Result<T, TError>;

    // Let smart constructors return the bare value or the bare error.
    public static implicit operator Result<T, TError>(T value) => new Ok(value);
    public static implicit operator Result<T, TError>(TError error) => new Error(error);

    public TResult Match<TResult>(Func<T, TResult> ok, Func<TError, TResult> error) => this switch
    {
        Ok o => ok(o.Value),
        Error e => error(e.Reason),
        _ => throw new UnreachableException(),
    };

    public Result<TOut, TError> Map<TOut>(Func<T, TOut> map) =>
        Match<Result<TOut, TError>>(
            value => new Result<TOut, TError>.Ok(map(value)),
            error => new Result<TOut, TError>.Error(error));

    public Result<TOut, TError> Bind<TOut>(Func<T, Result<TOut, TError>> bind) =>
        Match(bind, error => new Result<TOut, TError>.Error(error));

    /// <summary>Turns a value that breaks the rule into an error; an existing error is kept as it is.</summary>
    public Result<T, TError> Ensure(Func<T, bool> rule, Func<T, TError> toError) =>
        Bind<T>(value => rule(value) ? new Ok(value) : new Error(toError(value)));

    public Result<T, TOut> MapError<TOut>(Func<TError, TOut> map) =>
        Match<Result<T, TOut>>(
            value => new Result<T, TOut>.Ok(value),
            error => new Result<T, TOut>.Error(map(error)));
}
