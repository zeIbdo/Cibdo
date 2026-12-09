using System.Security.Cryptography;

using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Cibdo.Infrastructure.Authentication;

public sealed class JwtSigningKeys : IDisposable
{
    private readonly List<RSA> _rsaInstances = [];

    public JwtSigningKeys(IOptions<JwtOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var jwtOptions = options.Value;
        var keys = new List<RsaSecurityKey>();

        foreach (var keyOptions in jwtOptions.Keys)
        {
            var rsa = RSA.Create();
            _rsaInstances.Add(rsa);
            rsa.ImportPkcs8PrivateKey(Convert.FromBase64String(keyOptions.PrivateKey), out _);
            keys.Add(new RsaSecurityKey(rsa) { KeyId = keyOptions.Id });
        }

        All = keys;
        Active = keys.Single(k => k.KeyId == jwtOptions.ActiveKeyId);
        SigningCredentials = new SigningCredentials(Active, SecurityAlgorithms.RsaSha256);
    }

    public IReadOnlyList<RsaSecurityKey> All { get; }

    public RsaSecurityKey Active { get; }

    public SigningCredentials SigningCredentials { get; }

    public void Dispose()
    {
        foreach (var rsa in _rsaInstances)
        {
            rsa.Dispose();
        }
    }
}
