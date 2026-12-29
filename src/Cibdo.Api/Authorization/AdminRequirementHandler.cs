using Cibdo.Api.Extensions;
using Cibdo.Application.Users;
using Cibdo.Domain.Users;

using Microsoft.AspNetCore.Authorization;

namespace Cibdo.Api.Authorization;

public sealed class AdminRequirementHandler : AuthorizationHandler<AdminRequirement>
{
    private readonly IUserQueries _userQueries;

    public AdminRequirementHandler(IUserQueries userQueries)
    {
        _userQueries = userQueries;
    }

    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, AdminRequirement requirement)
    {
        if (!context.User.IsInRole(nameof(UserRole.Admin)))
        {
            return;
        }
        if (context.User.GetUserId() is not { } userId)
        {
            return;
        }
        if (await _userQueries.IsActiveAdminAsync(userId))
        {
            context.Succeed(requirement);
        }
    }
}
