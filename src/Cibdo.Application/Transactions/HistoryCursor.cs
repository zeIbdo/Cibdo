using System.Buffers.Binary;
using System.Buffers.Text;

namespace Cibdo.Application.Transactions;

public readonly record struct HistoryCursor(DateTimeOffset CreatedAt, Guid EntryId)
{
    private const int TicksLength = sizeof(long);
    private const int EncodedLength = TicksLength + 16;

    public string Encode()
    {
        Span<byte> bytes = stackalloc byte[EncodedLength];
        BinaryPrimitives.WriteInt64BigEndian(bytes, CreatedAt.UtcTicks);
        EntryId.TryWriteBytes(bytes[TicksLength..]);
        return Base64Url.EncodeToString(bytes);
    }

    public static bool TryDecode(string? value, out HistoryCursor cursor)
    {
        cursor = default;
        if (string.IsNullOrEmpty(value)
            || !Base64Url.IsValid(value, out var decodedLength)
            || decodedLength != EncodedLength)
        {
            return false;
        }

        Span<byte> bytes = stackalloc byte[EncodedLength];
        if (!Base64Url.TryDecodeFromChars(value, bytes, out var written) || written != EncodedLength)
        {
            return false;
        }

        var ticks = BinaryPrimitives.ReadInt64BigEndian(bytes);
        if (ticks < DateTimeOffset.MinValue.UtcTicks || ticks > DateTimeOffset.MaxValue.UtcTicks)
        {
            return false;
        }

        cursor = new HistoryCursor(new DateTimeOffset(ticks, TimeSpan.Zero), new Guid(bytes[TicksLength..]));
        return true;
    }
}
