using Cibdo.Application.Authentication;

using FluentValidation;

using Microsoft.Extensions.DependencyInjection;

namespace Cibdo.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);
        services.AddScoped<SessionIssuer>();
        services.AddScoped<FailedLoginRecorder>();

        return services;
    }
}
