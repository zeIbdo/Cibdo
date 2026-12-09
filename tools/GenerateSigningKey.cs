#:property PublishAot=false

// Generates an RSA 2048 signing key for Cibdo's access tokens.
// Run from the repository root: dotnet run tools/GenerateSigningKey.cs

using System.Security.Cryptography;

using var rsa = RSA.Create(2048);

var privateKey = Convert.ToBase64String(rsa.ExportPkcs8PrivateKey());
var suffix = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(2));
var keyId = $"cibdo-{DateTime.UtcNow:yyyyMMdd}-{suffix}";

Console.WriteLine($"Key ID: {keyId}");
Console.WriteLine();
Console.WriteLine("Run these to store the key in user-secrets:");
Console.WriteLine($"dotnet user-secrets set \"Jwt:ActiveKeyId\" \"{keyId}\" --project src/Cibdo.Api");
Console.WriteLine($"dotnet user-secrets set \"Jwt:Keys:0:Id\" \"{keyId}\" --project src/Cibdo.Api");
Console.WriteLine($"dotnet user-secrets set \"Jwt:Keys:0:PrivateKey\" \"{privateKey}\" --project src/Cibdo.Api");
