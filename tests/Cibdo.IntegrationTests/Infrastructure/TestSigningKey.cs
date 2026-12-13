using System.Security.Cryptography;

namespace Cibdo.IntegrationTests.Infrastructure;

public static class TestSigningKey
{
    public const string Id = "integration-test-key";

    public static readonly string PrivateKey = CreatePrivateKey();

    private static string CreatePrivateKey()
    {
        using var rsa = RSA.Create(2048);
        return Convert.ToBase64String(rsa.ExportPkcs8PrivateKey());
    }
}
