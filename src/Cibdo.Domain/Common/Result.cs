namespace Cibdo.Domain.Common;

public class Result : IFailureFactory<Result>
{
    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public Error Error { get; }
    protected Result(bool isSuccess, Error error)
    {
        ArgumentNullException.ThrowIfNull(error);
        if ((isSuccess && error != Error.None) || (!isSuccess && error == Error.None))
        {
            throw new InvalidOperationException("A successful result can't have an error, and a failed result must have one");
        }
        IsSuccess = isSuccess;
        Error = error;
    }

    public static Result Success() => new Result(true, Error.None);
    public static Result Failure(Error error) => new Result(false, error);
    public static Result<TValue> Success<TValue>(TValue value) => new(value, true, Error.None);
    public static Result<TValue> Failure<TValue>(Error error) => new(default, false, error);
    public static implicit operator Result(Error error) => Failure(error);

    static Result IFailureFactory<Result>.CreateFailure(Error error) => Failure(error);
}

public sealed class Result<TValue> : Result, IFailureFactory<Result<TValue>>
{
    private readonly TValue? _value;
    internal Result(TValue? value, bool isSuccess, Error error) : base(isSuccess, error)
    {
        _value = value;
    }
    public TValue Value => IsSuccess ? _value! : throw new InvalidOperationException("Cannot read the value of a failed result.");
    public static implicit operator Result<TValue>(TValue value) => Success<TValue>(value);
    public static implicit operator Result<TValue>(Error error) => Failure<TValue>(error);

    static Result<TValue> IFailureFactory<Result<TValue>>.CreateFailure(Error error) => Failure<TValue>(error);
}
