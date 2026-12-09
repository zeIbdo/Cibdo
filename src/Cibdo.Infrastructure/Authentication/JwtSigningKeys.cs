using System.Buffers.Text;
using System.Security.Cryptography;

using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Cibdo.Infrastructure.Authentication;

public sealed class JwtSigningKeys : IDisposable
{
    private readonly List<RSA> _rsaInstances = [];
    private readonly List<SigningKey> _signingKeys = [];

    public JwtSigningKeys(IOptions<JwtOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var keys = new List<RsaSecurityKey>();
        var publicKeys = new List<PublicJsonWebKey>();

        foreach (var keyOptions in options.Value.Keys)
        {
            var rsa = RSA.Create();
            _rsaInstances.Add(rsa);
            rsa.ImportPkcs8PrivateKey(Convert.FromBase64String(keyOptions.PrivateKey), out _);

            var key = new RsaSecurityKey(rsa) { KeyId = keyOptions.Id };
            keys.Add(key);
            publicKeys.Add(ToPublicJsonWebKey(keyOptions.Id, rsa.ExportParameters(includePrivateParameters: false)));
            _signingKeys.Add(new SigningKey(
                new SigningCredentials(key, SecurityAlgorithms.RsaSha256),
                keyOptions.ActivatesAt ?? DateTimeOffset.MinValue));
        }

        All = keys;
        PublicKeys = publicKeys;
    }

    public IReadOnlyList<RsaSecurityKey> All { get; }

    public IReadOnlyList<PublicJsonWebKey> PublicKeys { get; }

    public SigningCredentials GetSigningCredentials(DateTimeOffset now)
    {
        var newestActive = _signingKeys
            .Where(k => k.ActivatesAt <= now)
            .OrderByDescending(k => k.ActivatesAt)
            .FirstOrDefault();

        return newestActive?.Credentials
            ?? throw new InvalidOperationException("No JWT signing key is active yet.");
    }

    public void Dispose()
    {
        foreach (var rsa in _rsaInstances)
        {
            rsa.Dispose();
        }
    }

    private static PublicJsonWebKey ToPublicJsonWebKey(string keyId, RSAParameters publicParameters) => new(
        Kty: "RSA",
        Kid: keyId,
        Use: "sig",
        Alg: SecurityAlgorithms.RsaSha256,
        N: Base64Url.EncodeToString(publicParameters.Modulus),
        E: Base64Url.EncodeToString(publicParameters.Exponent));

    private sealed record SigningKey(SigningCredentials Credentials, DateTimeOffset ActivatesAt);
}
