using Cibdo.Application.Abstractions.Behaviors;
using Cibdo.Domain.Common;

using FluentValidation;

using Mediator;

namespace Cibdo.UnitTests.Application.Abstractions.Behaviors;

public class ValidationBehaviorTests
{
    private sealed record TestCommand(string Name) : ICommand<Result<Guid>>;

    private sealed class NameRequiredValidator : AbstractValidator<TestCommand>
    {
        public NameRequiredValidator()
        {
            RuleFor(c => c.Name).NotEmpty();
        }
    }

    [Fact]
    public async Task Handle_InvalidMessage_ReturnsValidationErrorWithoutCallingHandler()
    {
        var behavior = new ValidationBehavior<TestCommand, Result<Guid>>([new NameRequiredValidator()]);
        var handlerCalled = false;

        var result = await behavior.Handle(
            new TestCommand(string.Empty),
            (_, _) =>
            {
                handlerCalled = true;
                return ValueTask.FromResult(Result.Success(Guid.NewGuid()));
            },
            CancellationToken.None);

        Assert.False(handlerCalled);
        Assert.True(result.IsFailure);
        var validationError = Assert.IsType<ValidationError>(result.Error);
        var error = Assert.Single(validationError.Errors);
        Assert.Equal("Name", error.Code);
        Assert.Equal(ErrorType.Validation, error.Type);
    }

    [Fact]
    public async Task Handle_ValidMessage_CallsHandlerAndReturnsItsResult()
    {
        var behavior = new ValidationBehavior<TestCommand, Result<Guid>>([new NameRequiredValidator()]);
        var id = Guid.NewGuid();
        var handlerCalled = false;

        var result = await behavior.Handle(
            new TestCommand("ali"),
            (_, _) =>
            {
                handlerCalled = true;
                return ValueTask.FromResult(Result.Success(id));
            },
            CancellationToken.None);

        Assert.True(handlerCalled);
        Assert.True(result.IsSuccess);
        Assert.Equal(id, result.Value);
    }

    [Fact]
    public async Task Handle_NoValidators_CallsHandler()
    {
        var behavior = new ValidationBehavior<TestCommand, Result<Guid>>([]);
        var handlerCalled = false;

        await behavior.Handle(
            new TestCommand(string.Empty),
            (_, _) =>
            {
                handlerCalled = true;
                return ValueTask.FromResult(Result.Success(Guid.NewGuid()));
            },
            CancellationToken.None);

        Assert.True(handlerCalled);
    }
}
