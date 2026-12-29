using Microsoft.AspNetCore.Authorization;

namespace Cibdo.Api.Authorization;

public sealed class AdminRequirement : IAuthorizationRequirement
{
    public const string PolicyName = "admin";
}
