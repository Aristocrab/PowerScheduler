using System.Security.Cryptography;
using System.Text;

namespace PowerScheduler.Application.Features.Auth;

public static class RefreshTokenGenerator
{
    public static string Generate() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));

    public static string Hash(string token) =>
        Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
