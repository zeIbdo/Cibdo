using System.Net;
using System.Net.Http.Json;

namespace Cibdo.IntegrationTests.Infrastructure;

public static class ProblemAssert
{
    public static async Task<ProblemBody> HasCodeAsync(
        HttpResponseMessage response,
        HttpStatusCode expectedStatus,
        string expectedCode,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(response);

        Assert.Equal(expectedStatus, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var problem = await response.Content.ReadFromJsonAsync<ProblemBody>(cancellationToken);
        Assert.NotNull(problem);
        Assert.Equal((int)expectedStatus, problem.Status);
        Assert.Equal(expectedCode, problem.Code);

        return problem;
    }
}
