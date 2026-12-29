using Cibdo.Api.CommandLine;
using Cibdo.Api.Endpoints.Admin;
using Cibdo.Api.Endpoints.Authentication;
using Cibdo.Api.Endpoints.Currencies;
using Cibdo.Api.Endpoints.Payments;
using Cibdo.Api.Endpoints.Transfers;
using Cibdo.Api.Endpoints.Users;
using Cibdo.Api.Endpoints.Wallets;
using Cibdo.Api.Endpoints.Webhooks;
using Cibdo.Api.Extensions;
using Cibdo.Api.OpenApi;
using Cibdo.Application;
using Cibdo.Application.Abstractions.Behaviors;
using Cibdo.Infrastructure;

using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer<BearerSecuritySchemeTransformer>();
    options.AddOperationTransformer<BearerSecurityRequirementTransformer>();
});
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

if (args is [MakeAdminCommandLine.Name, var login])
{
    return await MakeAdminCommandLine.RunAsync(app.Services, login);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler();
}

app.UseStatusCodePages();
app.UseHttpsRedirection();

app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options => options.AddPreferredSecuritySchemes(BearerSecuritySchemeTransformer.SchemeName));
}

app.MapJwksEndpoint();
app.MapAuthEndpoints();
app.MapUserEndpoints();
app.MapWalletEndpoints();
app.MapCurrencyEndpoints();
app.MapTransferEndpoints();
app.MapPaymentEndpoints();
app.MapWebhookEndpoints();
app.MapAdminEndpoints();

await app.RunAsync();

return 0;
