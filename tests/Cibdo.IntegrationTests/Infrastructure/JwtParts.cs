using System.Buffers.Text;
using System.Text;
using System.Text.Json.Nodes;

namespace Cibdo.IntegrationTests.Infrastructure;

public static class JwtParts
{
    public static JsonObject ReadHeader(string token) => Decode(Split(token)[0]);

    public static JsonObject ReadPayload(string token) => Decode(Split(token)[1]);

    public static string Encode(JsonObject part)
    {
        ArgumentNullException.ThrowIfNull(part);

        return Base64Url.EncodeToString(Encoding.UTF8.GetBytes(part.ToJsonString()));
    }

    public static string[] Split(string token)
    {
        ArgumentNullException.ThrowIfNull(token);

        var parts = token.Split('.');
        Assert.Equal(3, parts.Length);
        return parts;
    }

    private static JsonObject Decode(string part) =>
        JsonNode.Parse(Base64Url.DecodeFromChars(part))?.AsObject()
            ?? throw new InvalidOperationException("The token part is not a JSON object.");
}
