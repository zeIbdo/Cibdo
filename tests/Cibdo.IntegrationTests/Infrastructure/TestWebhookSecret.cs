using System.Security.Cryptography;

namespace Cibdo.IntegrationTests.Infrastructure;

public static class TestWebhookSecret
{
    public static readonly byte[] Key = RandomNumberGenerator.GetBytes(32);

    public static readonly string Value = $"whsec_{Convert.ToBase64String(Key)}";
}
