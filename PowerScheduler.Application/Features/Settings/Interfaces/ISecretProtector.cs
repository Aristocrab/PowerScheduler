namespace PowerScheduler.Application.Features.Settings.Interfaces;

/// <summary>
/// Port for encrypting secrets (such as API keys) before they are stored.
/// </summary>
public interface ISecretProtector
{
    string Protect(string secret);

    /// <summary>
    /// Returns the secret, or null when the stored value cannot be decrypted (for example after a key change).
    /// </summary>
    string? Unprotect(string protectedSecret);
}
