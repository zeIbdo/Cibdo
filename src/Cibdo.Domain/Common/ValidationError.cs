namespace Cibdo.Domain.Common;

public sealed record ValidationError : Error
{
    public ValidationError(IReadOnlyList<Error> errors)
        : base("Validation.Failed", "One or more validation errors occurred.", ErrorType.Validation)
    {
        ArgumentNullException.ThrowIfNull(errors);
        Errors = errors;
    }

    public IReadOnlyList<Error> Errors { get; }
}
