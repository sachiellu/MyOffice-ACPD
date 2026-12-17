using System.Text.RegularExpressions;

namespace MyOfficeAcpd.Validation;

public static partial class AccountInputValidator
{
    private static readonly Regex IdempotencyKeyPattern = GeneratedIdempotencyKeyPattern();

    [GeneratedRegex("^[A-Za-z0-9_-]{1,64}$")]
    private static partial Regex GeneratedIdempotencyKeyPattern();

    public static bool TryValidateIdempotencyKey(string? headerValue, out string? error)
    {
        error = null;
        if (string.IsNullOrEmpty(headerValue))
        {
            error = "Idempotency-Key header is required.";
            return false;
        }

        if (headerValue.Length is < 1 or > 64 || !IdempotencyKeyPattern.IsMatch(headerValue))
        {
            error = "Idempotency-Key is invalid.";
            return false;
        }

        return true;
    }

    public static bool TryNormalizeAccountFields(string? name, string? email, out string normalizedName, out string normalizedEmail, out string? error)
    {
        normalizedName = name?.Trim() ?? string.Empty;
        normalizedEmail = email?.Trim() ?? string.Empty;
        error = null;

        if (string.IsNullOrEmpty(normalizedName) || normalizedName.Length > 60)
        {
            error = "name is invalid.";
            return false;
        }

        if (string.IsNullOrEmpty(normalizedEmail) || normalizedEmail.Length > 60)
        {
            error = "email is invalid.";
            return false;
        }

        if (normalizedEmail.Any(char.IsWhiteSpace))
        {
            error = "email is invalid.";
            return false;
        }

        var atCount = normalizedEmail.Count(c => c == '@');
        if (atCount != 1)
        {
            error = "email is invalid.";
            return false;
        }

        var parts = normalizedEmail.Split('@');
        if (parts[0].Length == 0 || parts[1].Length == 0)
        {
            error = "email is invalid.";
            return false;
        }

        return true;
    }

    public static bool ContentEquivalent(string nameA, string emailA, string nameB, string emailB) =>
        string.Equals(nameA, nameB, StringComparison.Ordinal) &&
        string.Equals(emailA, emailB, StringComparison.Ordinal);
}