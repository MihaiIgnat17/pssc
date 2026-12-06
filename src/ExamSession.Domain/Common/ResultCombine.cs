namespace ExamSession.Domain.Common;

public static class Result
{
    /// <summary>Combines independent results, reporting every error in argument order instead of only the first.</summary>
    public static Result<TOut, IReadOnlyList<TError>> Combine<T1, T2, T3, T4, T5, T6, TOut, TError>(
        Result<T1, TError> first,
        Result<T2, TError> second,
        Result<T3, TError> third,
        Result<T4, TError> fourth,
        Result<T5, TError> fifth,
        Result<T6, TError> sixth,
        Func<T1, T2, T3, T4, T5, T6, TOut> combine)
    {
        if (first is Result<T1, TError>.Ok(var v1)
            && second is Result<T2, TError>.Ok(var v2)
            && third is Result<T3, TError>.Ok(var v3)
            && fourth is Result<T4, TError>.Ok(var v4)
            && fifth is Result<T5, TError>.Ok(var v5)
            && sixth is Result<T6, TError>.Ok(var v6))
        {
            return new Result<TOut, IReadOnlyList<TError>>.Ok(combine(v1, v2, v3, v4, v5, v6));
        }

        return new Result<TOut, IReadOnlyList<TError>>.Error(
            [.. ErrorsOf(first), .. ErrorsOf(second), .. ErrorsOf(third), .. ErrorsOf(fourth), .. ErrorsOf(fifth), .. ErrorsOf(sixth)]);
    }

    private static IEnumerable<TError> ErrorsOf<T, TError>(Result<T, TError> result) =>
        result.Match<IEnumerable<TError>>(_ => [], error => [error]);
}
