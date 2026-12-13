using System.Buffers.Text;

using Cibdo.Application.Transactions;

namespace Cibdo.UnitTests.Application.Transactions;

public class HistoryCursorTests
{
    [Fact]
    public void Encode_ThenDecode_ReturnsTheSameCursor()
    {
        var cursor = new HistoryCursor(new DateTimeOffset(2026, 12, 13, 19, 30, 15, 123, TimeSpan.Zero), Guid.CreateVersion7());

        var decoded = HistoryCursor.TryDecode(cursor.Encode(), out var result);

        Assert.True(decoded);
        Assert.Equal(cursor, result);
    }

    [Fact]
    public void Encode_ReturnsUrlSafeText()
    {
        var cursor = new HistoryCursor(DateTimeOffset.UtcNow, Guid.CreateVersion7());

        var encoded = cursor.Encode();

        Assert.DoesNotContain("+", encoded, StringComparison.Ordinal);
        Assert.DoesNotContain("/", encoded, StringComparison.Ordinal);
        Assert.DoesNotContain("=", encoded, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not a cursor")]
    [InlineData("AAAA")]
    [InlineData("!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!")]
    [InlineData("AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=====")]
    public void TryDecode_InvalidText_ReturnsFalse(string? value)
    {
        var decoded = HistoryCursor.TryDecode(value, out _);

        Assert.False(decoded);
    }

    [Fact]
    public void TryDecode_TooManyBytes_ReturnsFalse()
    {
        var value = Base64Url.EncodeToString(new byte[25]);

        var decoded = HistoryCursor.TryDecode(value, out _);

        Assert.False(decoded);
    }
}
