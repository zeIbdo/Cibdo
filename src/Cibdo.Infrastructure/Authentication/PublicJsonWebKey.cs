namespace Cibdo.Infrastructure.Authentication;

public sealed record PublicJsonWebKey(string Kty, string Kid, string Use, string Alg, string N, string E);
