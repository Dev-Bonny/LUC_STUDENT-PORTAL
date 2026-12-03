namespace LUC.StudentPortal.Integration;

public enum BcOutcome
{
    Success,
    NotFound,
    TemporaryFailure,
    PermanentFailure
}

public class BcResult<T>
{
    public BcOutcome Outcome { get; private init; }
    public T? Value { get; private init; }
    public int? HttpStatus { get; private init; }
    public string? Error { get; private init; }

    public bool IsSuccess => Outcome == BcOutcome.Success;

    public static BcResult<T> Ok(T value, int httpStatus) =>
        new() { Outcome = BcOutcome.Success, Value = value, HttpStatus = httpStatus };

    public static BcResult<T> NotFound(int httpStatus) =>
        new() { Outcome = BcOutcome.NotFound, HttpStatus = httpStatus };

    public static BcResult<T> Temporary(int? httpStatus, string error) =>
        new() { Outcome = BcOutcome.TemporaryFailure, HttpStatus = httpStatus, Error = error };

    public static BcResult<T> Permanent(int httpStatus, string error) =>
        new() { Outcome = BcOutcome.PermanentFailure, HttpStatus = httpStatus, Error = error };
}