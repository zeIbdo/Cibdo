using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

using Cibdo.Application.Abstractions.Authentication;
using Cibdo.Domain.Users;

using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Cibdo.Infrastructure.Authentication;

public sealed class JwtTokenService : ITokenService
{
    public const string AccessTokenType = "at+jwt";

    public const string UsernameClaim = "preferred_username";

    public const string RoleClaim = "role";

    private const int RefreshTokenSizeInBytes = 32;

    private readonly JwtOptions _options;
    private readonly JwtSigningKeys _signingKeys;
    private readonly TimeProvider _timeProvider;
    private readonly JsonWebTokenHandler _tokenHandler = new();

    public JwtTokenService(IOptions<JwtOptions> options, JwtSigningKeys signingKeys, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(options);

        _options = options.Value;
        _signingKeys = signingKeys;
        _timeProvider = timeProvider;
    }

    public TimeSpan RefreshTokenLifetime => _options.RefreshTokenLifetime;

    public AccessToken CreateAccessToken(User user)
    {
        ArgumentNullException.ThrowIfNull(user);

        var now = _timeProvider.GetUtcNow();
        var expiresAt = now + _options.AccessTokenLifetime;

        var descriptor = new SecurityTokenDescriptor
        {
            TokenType = AccessTokenType,
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = expiresAt.UtcDateTime,
            SigningCredentials = _signingKeys.GetSigningCredentials(now),
            Claims = new Dictionary<string, object>
            {
                [JwtRegisteredClaimNames.Sub] = user.Id.ToString(),
                [UsernameClaim] = user.Username,
                [RoleClaim] = user.Role.ToString(),
                [JwtRegisteredClaimNames.Jti] = Guid.NewGuid().ToString()
            }
        };

        return new AccessToken(_tokenHandler.CreateToken(descriptor), expiresAt);
    }

    public GeneratedRefreshToken CreateRefreshToken()
    {
        var token = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(RefreshTokenSizeInBytes));

        return new GeneratedRefreshToken(token, HashRefreshToken(token));
    }

    public string HashRefreshToken(string refreshToken)
    {
        ArgumentNullException.ThrowIfNull(refreshToken);

        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken)));
    }
}
