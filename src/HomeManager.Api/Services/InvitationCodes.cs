using System.Security.Cryptography;
using System.Text;

namespace HomeManager.Api.Services;

/// <summary>
/// Generates and hashes single-use invitation codes.
/// </summary>
internal static class InvitationCodes
{
    private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    private const int DefaultLength = 8;

    public static string Generate(int length = DefaultLength)
        => RandomNumberGenerator.GetString(Alphabet, length);

    public static string Hash(string code)
    {
        var normalized = code.Trim().ToUpperInvariant();
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(normalized));
        return Convert.ToHexString(bytes);
    }
}
