using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using PowerScheduler.Application.Features.Settings.Interfaces;

namespace PowerScheduler.Application.Features.Settings;

public sealed class DataProtectionSecretProtector : ISecretProtector
{
    private const string Purpose = "PowerScheduler.Settings.Secrets";

    private readonly IDataProtector _protector;

    public DataProtectionSecretProtector(IDataProtectionProvider provider)
    {
        _protector = provider.CreateProtector(Purpose);
    }

    public string Protect(string secret) => _protector.Protect(secret);

    public string? Unprotect(string protectedSecret)
    {
        try
        {
            return _protector.Unprotect(protectedSecret);
        }
        catch (CryptographicException)
        {
            return null;
        }
    }
}
