using Cibdo.Domain.Users;

namespace Cibdo.UnitTests.Domain.Users;

public class UserTests
{
    private static readonly Guid TierId = Guid.CreateVersion7();
    private const string PasswordHash = "AQAAAAIAAYagAAAAEhashed-value";

    private static User CreateUser(string? phone = null) =>
        User.Create("ali", "ali@mail.com", PasswordHash, TierId, phone).Value;

    [Fact]
    public void MakeAdmin_RegularUser_BecomesAdmin()
    {
        var user = CreateUser();

        var result = user.MakeAdmin();

        Assert.True(result.IsSuccess);
        Assert.Equal(UserRole.Admin, user.Role);
    }

    [Fact]
    public void MakeAdmin_AlreadyAdmin_ReturnsAlreadyAdmin()
    {
        var user = CreateUser();
        user.MakeAdmin();

        Assert.Equal(UserErrors.AlreadyAdmin, user.MakeAdmin().Error);
    }

    [Fact]
    public void Create_ValidInput_ReturnsActiveRegularUser()
    {
        var result = User.Create("ali", "ali@mail.com", PasswordHash, TierId);

        Assert.True(result.IsSuccess);
        var user = result.Value;
        Assert.NotEqual(Guid.Empty, user.Id);
        Assert.Equal("ali", user.Username);
        Assert.Equal("ali@mail.com", user.Email);
        Assert.Equal(PasswordHash, user.PasswordHash);
        Assert.Equal(TierId, user.TierId);
        Assert.Null(user.Phone);
        Assert.Equal(UserRole.User, user.Role);
        Assert.Equal(UserStatus.Active, user.Status);
    }

    [Fact]
    public void Create_MixedCaseWithSpaces_NormalizesUsernameAndEmail()
    {
        var result = User.Create("  Ali_99 ", " Ali@Mail.COM ", PasswordHash, TierId);

        Assert.True(result.IsSuccess);
        Assert.Equal("ali_99", result.Value.Username);
        Assert.Equal("ali@mail.com", result.Value.Email);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("ab")]
    [InlineData("1ali")]
    [InlineData("_ali")]
    [InlineData("ali$")]
    [InlineData("ali veli")]
    [InlineData("аli")]
    public void Create_InvalidUsername_ReturnsInvalidUsernameError(string? username)
    {
        var result = User.Create(username!, "ali@mail.com", PasswordHash, TierId);

        Assert.True(result.IsFailure);
        Assert.Equal(UserErrors.InvalidUsername, result.Error);
    }

    [Fact]
    public void Create_UsernameOverMaxLength_ReturnsInvalidUsernameError()
    {
        var username = "a" + new string('b', User.MaxUsernameLength);

        var result = User.Create(username, "ali@mail.com", PasswordHash, TierId);

        Assert.True(result.IsFailure);
        Assert.Equal(UserErrors.InvalidUsername, result.Error);
    }

    [Fact]
    public void Create_UsernameAtMinAndMaxLength_Succeeds()
    {
        var shortest = new string('a', User.MinUsernameLength);
        var longest = new string('a', User.MaxUsernameLength);

        Assert.True(User.Create(shortest, "a@mail.com", PasswordHash, TierId).IsSuccess);
        Assert.True(User.Create(longest, "b@mail.com", PasswordHash, TierId).IsSuccess);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("ali")]
    [InlineData("ali@")]
    [InlineData("@mail.com")]
    [InlineData("ali@localhost")]
    [InlineData("Ali <ali@mail.com>")]
    public void Create_InvalidEmail_ReturnsInvalidEmailError(string? email)
    {
        var result = User.Create("ali", email!, PasswordHash, TierId);

        Assert.True(result.IsFailure);
        Assert.Equal(UserErrors.InvalidEmail, result.Error);
    }

    [Theory]
    [InlineData("+994501234567", "+994501234567")]
    [InlineData("+994 50-123-45-67", "+994501234567")]
    public void Create_ValidPhone_StoresNormalizedPhone(string phone, string expected)
    {
        var result = User.Create("ali", "ali@mail.com", PasswordHash, TierId, phone);

        Assert.True(result.IsSuccess);
        Assert.Equal(expected, result.Value.Phone);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_NoPhone_StoresNull(string? phone)
    {
        var result = User.Create("ali", "ali@mail.com", PasswordHash, TierId, phone);

        Assert.True(result.IsSuccess);
        Assert.Null(result.Value.Phone);
    }

    [Theory]
    [InlineData("994501234567")]
    [InlineData("+9945")]
    [InlineData("+99450123456789012")]
    [InlineData("+99450abc4567")]
    public void Create_InvalidPhone_ReturnsInvalidPhoneError(string phone)
    {
        var result = User.Create("ali", "ali@mail.com", PasswordHash, TierId, phone);

        Assert.True(result.IsFailure);
        Assert.Equal(UserErrors.InvalidPhone, result.Error);
    }

    [Fact]
    public void Create_EmptyTierId_ReturnsInvalidTierError()
    {
        var result = User.Create("ali", "ali@mail.com", PasswordHash, Guid.Empty);

        Assert.True(result.IsFailure);
        Assert.Equal(UserErrors.InvalidTier, result.Error);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_EmptyPasswordHash_ReturnsInvalidPasswordHashError(string? passwordHash)
    {
        var result = User.Create("ali", "ali@mail.com", passwordHash!, TierId);

        Assert.True(result.IsFailure);
        Assert.Equal(UserErrors.InvalidPasswordHash, result.Error);
    }

    [Fact]
    public void Suspend_ActiveUser_SuspendsUser()
    {
        var user = CreateUser();

        var result = user.Suspend();

        Assert.True(result.IsSuccess);
        Assert.Equal(UserStatus.Suspended, user.Status);
    }

    [Fact]
    public void Suspend_AlreadySuspended_ReturnsAlreadySuspendedError()
    {
        var user = CreateUser();
        user.Suspend();

        var result = user.Suspend();

        Assert.True(result.IsFailure);
        Assert.Equal(UserErrors.AlreadySuspended, result.Error);
    }

    [Fact]
    public void Reactivate_SuspendedUser_ActivatesUser()
    {
        var user = CreateUser();
        user.Suspend();

        var result = user.Reactivate();

        Assert.True(result.IsSuccess);
        Assert.Equal(UserStatus.Active, user.Status);
    }

    [Fact]
    public void Reactivate_AlreadyActive_ReturnsAlreadyActiveError()
    {
        var user = CreateUser();

        var result = user.Reactivate();

        Assert.True(result.IsFailure);
        Assert.Equal(UserErrors.AlreadyActive, result.Error);
    }

    [Fact]
    public void ChangeTier_ValidTier_ChangesTier()
    {
        var user = CreateUser();
        var newTierId = Guid.CreateVersion7();

        var result = user.ChangeTier(newTierId);

        Assert.True(result.IsSuccess);
        Assert.Equal(newTierId, user.TierId);
    }

    [Fact]
    public void ChangeTier_SameTier_ReturnsAlreadyInTier()
    {
        var user = CreateUser();

        Assert.Equal(UserErrors.AlreadyInTier, user.ChangeTier(TierId).Error);
    }

    [Fact]
    public void ChangeTier_EmptyTier_ReturnsErrorAndKeepsOldTier()
    {
        var user = CreateUser();

        var result = user.ChangeTier(Guid.Empty);

        Assert.True(result.IsFailure);
        Assert.Equal(UserErrors.InvalidTier, result.Error);
        Assert.Equal(TierId, user.TierId);
    }

    [Fact]
    public void ChangePasswordHash_ValidHash_ChangesHash()
    {
        var user = CreateUser();

        var result = user.ChangePasswordHash("new-hash");

        Assert.True(result.IsSuccess);
        Assert.Equal("new-hash", user.PasswordHash);
    }

    [Fact]
    public void ChangePasswordHash_EmptyHash_ReturnsErrorAndKeepsOldHash()
    {
        var user = CreateUser();

        var result = user.ChangePasswordHash("  ");

        Assert.True(result.IsFailure);
        Assert.Equal(UserErrors.InvalidPasswordHash, result.Error);
        Assert.Equal(PasswordHash, user.PasswordHash);
    }
}
