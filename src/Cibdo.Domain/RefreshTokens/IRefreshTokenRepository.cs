namespace Cibdo.Domain.RefreshTokens;

public interface IRefreshTokenRepository
{
    void Add(RefreshToken refreshToken);
}
