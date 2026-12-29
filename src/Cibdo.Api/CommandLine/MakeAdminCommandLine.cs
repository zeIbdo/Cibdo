using Cibdo.Application.Users.MakeAdmin;

using Mediator;

namespace Cibdo.Api.CommandLine;

public static class MakeAdminCommandLine
{
    public const string Name = "make-admin";

    public static async Task<int> RunAsync(IServiceProvider services, string login)
    {
        await using var scope = services.CreateAsyncScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();

        var result = await sender.Send(new MakeAdminCommand(login));
        if (result.IsFailure)
        {
            await Console.Error.WriteLineAsync(result.Error.Description);
            return 1;
        }

        await Console.Out.WriteLineAsync($"{login} is now an admin. They must log in again to use it.");
        return 0;
    }
}
