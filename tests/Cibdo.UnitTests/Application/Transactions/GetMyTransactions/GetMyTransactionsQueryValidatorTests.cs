using Cibdo.Application.Transactions;
using Cibdo.Application.Transactions.GetMyTransactions;

using FluentValidation.TestHelper;

namespace Cibdo.UnitTests.Application.Transactions.GetMyTransactions;

public class GetMyTransactionsQueryValidatorTests
{
    private readonly GetMyTransactionsQueryValidator _validator = new();

    private static GetMyTransactionsQuery EmptyQuery() =>
        new(Guid.CreateVersion7(), Currency: null, Direction: null, Type: null, From: null, To: null, Limit: null, Cursor: null);

    [Fact]
    public void Validate_NoFilters_HasNoErrors()
    {
        var result = _validator.TestValidate(EmptyQuery());

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_AllValidFilters_HasNoErrors()
    {
        var cursor = new HistoryCursor(DateTimeOffset.UtcNow, Guid.CreateVersion7()).Encode();
        var query = EmptyQuery() with
        {
            Currency = "usd",
            Direction = "OUT",
            Type = "transfer",
            From = DateTimeOffset.UtcNow.AddDays(-7),
            To = DateTimeOffset.UtcNow,
            Limit = 100,
            Cursor = cursor
        };

        var result = _validator.TestValidate(query);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public void Validate_LimitOutOfRange_HasLimitError(int limit)
    {
        var result = _validator.TestValidate(EmptyQuery() with { Limit = limit });

        result.ShouldHaveValidationErrorFor(q => q.Limit);
    }

    [Fact]
    public void Validate_UnknownDirection_HasDirectionError()
    {
        var result = _validator.TestValidate(EmptyQuery() with { Direction = "sideways" });

        result.ShouldHaveValidationErrorFor(q => q.Direction);
    }

    [Theory]
    [InlineData("payment")]
    [InlineData("1")]
    public void Validate_UnknownType_HasTypeError(string type)
    {
        var result = _validator.TestValidate(EmptyQuery() with { Type = type });

        result.ShouldHaveValidationErrorFor(q => q.Type);
    }

    [Fact]
    public void Validate_ToBeforeFrom_HasToError()
    {
        var now = DateTimeOffset.UtcNow;

        var result = _validator.TestValidate(EmptyQuery() with { From = now, To = now.AddDays(-1) });

        result.ShouldHaveValidationErrorFor(q => q.To);
    }

    [Fact]
    public void Validate_BrokenCursor_HasCursorError()
    {
        var result = _validator.TestValidate(EmptyQuery() with { Cursor = "broken" });

        result.ShouldHaveValidationErrorFor(q => q.Cursor);
    }
}
