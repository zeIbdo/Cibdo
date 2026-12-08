using Cibdo.Domain.Common;

using FluentValidation;

using Mediator;

namespace Cibdo.Application.Abstractions.Behaviors;

public sealed class ValidationBehavior<TMessage, TResponse> : IPipelineBehavior<TMessage, TResponse>
    where TMessage : notnull, IMessage
    where TResponse : IFailureFactory<TResponse>
{
    private readonly IEnumerable<IValidator<TMessage>> _validators;

    public ValidationBehavior(IEnumerable<IValidator<TMessage>> validators)
    {
        _validators = validators;
    }

    public async ValueTask<TResponse> Handle(
        TMessage message,
        MessageHandlerDelegate<TMessage, TResponse> next,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(next);

        var errors = new List<Error>();

        foreach (var validator in _validators)
        {
            var result = await validator.ValidateAsync(message, cancellationToken);
            errors.AddRange(result.Errors.Select(failure => Error.Validation(failure.PropertyName, failure.ErrorMessage)));
        }

        if (errors.Count > 0)
        {
            return TResponse.CreateFailure(new ValidationError(errors));
        }

        return await next(message, cancellationToken);
    }
}
