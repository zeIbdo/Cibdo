#:property PublishAot=false

// Generates an RSA 2048 signing key for Cibdo's access tokens and stores it in the API's user-secrets.
// The first key signs immediately. Every later key is published in the JWKS right away but only starts
// signing after one JWKS cache period, so services that cache the JWKS know the key before they see it.
// The private key is never printed.
// Run from the repository root: dotnet run tools/GenerateSigningKey.cs

using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

using var appSettings = JsonDocument.Parse(
    File.ReadAllText("src/Cibdo.Api/appsettings.json"),
    new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
var jwksCachePeriod = TimeSpan.Parse(
    appSettings.RootElement.GetProperty("Jwt").GetProperty("JwksCacheDuration").GetString()!,
    CultureInfo.InvariantCulture);

var existingSecrets = await RunUserSecretsAsync("list");
var usedSlots = Regex.Matches(existingSecrets, @"^Jwt:Keys:(\d+):Id\s=", RegexOptions.Multiline)
    .Select(match => int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture))
    .ToList();
var slot = usedSlots.Count == 0 ? 0 : usedSlots.Max() + 1;

using var rsa = RSA.Create(2048);
var privateKey = Convert.ToBase64String(rsa.ExportPkcs8PrivateKey());
var keyId = $"cibdo-{DateTime.UtcNow:yyyyMMdd}-{Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(2))}";
var activatesAt = slot == 0 ? DateTimeOffset.UtcNow : DateTimeOffset.UtcNow + jwksCachePeriod;

await RunUserSecretsAsync("set", $"Jwt:Keys:{slot}:Id", keyId);
await RunUserSecretsAsync("set", $"Jwt:Keys:{slot}:PrivateKey", privateKey);
await RunUserSecretsAsync("set", $"Jwt:Keys:{slot}:ActivatesAt", activatesAt.ToString("O", CultureInfo.InvariantCulture));

Console.WriteLine($"Added key {keyId} to slot Jwt:Keys:{slot}.");
Console.WriteLine(slot == 0
    ? "It signs tokens immediately."
    : $"It is published now and starts signing at {activatesAt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)} UTC.");

static async Task<string> RunUserSecretsAsync(params string[] arguments)
{
    var startInfo = new ProcessStartInfo("dotnet")
    {
        RedirectStandardOutput = true,
        RedirectStandardError = true
    };

    startInfo.ArgumentList.Add("user-secrets");
    foreach (var argument in arguments)
    {
        startInfo.ArgumentList.Add(argument);
    }

    startInfo.ArgumentList.Add("--project");
    startInfo.ArgumentList.Add("src/Cibdo.Api");

    using var process = Process.Start(startInfo)
        ?? throw new InvalidOperationException("Could not start the dotnet CLI.");

    var outputTask = process.StandardOutput.ReadToEndAsync();
    var errorTask = process.StandardError.ReadToEndAsync();
    await process.WaitForExitAsync();

    var output = await outputTask;
    var error = await errorTask;

    if (process.ExitCode != 0)
    {
        throw new InvalidOperationException($"dotnet user-secrets {arguments[0]} failed: {error}");
    }

    return output;
}
