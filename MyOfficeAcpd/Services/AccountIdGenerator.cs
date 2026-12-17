using System.Security.Cryptography;

namespace MyOfficeAcpd.Services;

public interface IAccountIdGenerator
{
    string Generate();
}

public sealed class AccountIdGenerator : IAccountIdGenerator
{
    private const string Chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";

    public string Generate()
    {
        Span<char> buffer = stackalloc char[20];
        Span<byte> random = stackalloc byte[20];
        RandomNumberGenerator.Fill(random);
        for (var i = 0; i < buffer.Length; i++)
        {
            buffer[i] = Chars[random[i] % Chars.Length];
        }

        return new string(buffer);
    }
}