namespace Cibdo.Application.Abstractions.Authentication;

public interface IPasswordHasher
{
    string Hash(string password);

    PasswordVerification Verify(string password, string? passwordHash);
}
