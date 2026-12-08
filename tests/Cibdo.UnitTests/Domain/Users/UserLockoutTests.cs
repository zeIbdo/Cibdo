using Cibdo.Domain.Users;

namespace Cibdo.UnitTests.Domain.Users;

public class UserLockoutTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 10, 0, 0, TimeSpan.Zero);

    private static User CreateUser() =>
        User.Create("ali", "ali@mail.com", "AQAAAAIAAYagAAAAEhashed-value", Guid.CreateVersion7()).Value;

    private static void FailLogins(User user, int times)
    {
        for (var i = 0; i < times; i++)
        {
            user.RecordFailedLogin(Now);
        }
    }

    [Fact]
    public void NewUser_IsNotLockedOut()
    {
        var user = CreateUser();

        Assert.False(user.IsLockedOut(Now));
        Assert.Equal(0, user.FailedLoginAttempts);
        Assert.Null(user.LockedUntil);
    }

    [Fact]
    public void RecordFailedLogin_BelowLimit_CountsWithoutLocking()
    {
        var user = CreateUser();

        FailLogins(user, User.MaxFailedLoginAttempts - 1);

        Assert.False(user.IsLockedOut(Now));
        Assert.Equal(User.MaxFailedLoginAttempts - 1, user.FailedLoginAttempts);
    }

    [Fact]
    public void RecordFailedLogin_ReachingLimit_LocksAndResetsCounter()
    {
        var user = CreateUser();

        FailLogins(user, User.MaxFailedLoginAttempts);

        Assert.True(user.IsLockedOut(Now));
        Assert.Equal(Now + User.LockoutDuration, user.LockedUntil);
        Assert.Equal(0, user.FailedLoginAttempts);
    }

    [Fact]
    public void IsLockedOut_AfterLockoutDuration_ReturnsFalse()
    {
        var user = CreateUser();

        FailLogins(user, User.MaxFailedLoginAttempts);

        Assert.True(user.IsLockedOut(Now + User.LockoutDuration - TimeSpan.FromSeconds(1)));
        Assert.False(user.IsLockedOut(Now + User.LockoutDuration));
    }

    [Fact]
    public void RecordSuccessfulLogin_ResetsCounterAndLock()
    {
        var user = CreateUser();
        FailLogins(user, User.MaxFailedLoginAttempts + 2);

        user.RecordSuccessfulLogin();

        Assert.False(user.IsLockedOut(Now));
        Assert.Equal(0, user.FailedLoginAttempts);
        Assert.Null(user.LockedUntil);
    }
}
