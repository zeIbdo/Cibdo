using Cibdo.Api.Endpoints.Authentication;
using Cibdo.Api.Endpoints.Users;
using Cibdo.Api.Extensions;
using Cibdo.Application;
using Cibdo.Application.Abstractions.Behaviors;
using Cibdo.Infrastructure;

using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddJwtAuthentication();
builder.Services.AddApiRateLimiting();
builder.Services.AddMediator(options =>
{
    options.ServiceLifetime = ServiceLifetime.Scoped;
    options.PipelineBehaviors = [typeof(ValidationBehavior<,>)];
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapJwksEndpoint();
app.MapAuthEndpoints();
app.MapUserEndpoints();

app.Run();
