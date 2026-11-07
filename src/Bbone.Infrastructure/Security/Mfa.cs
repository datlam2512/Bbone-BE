using System.Security.Cryptography;
using System.Text;
using Bbone.Application;
using Microsoft.AspNetCore.DataProtection;

namespace Bbone.Infrastructure.Security;

public sealed class SecretCipher(IDataProtectionProvider provider) : ISecretCipher
{
    readonly IDataProtector protector = provider.CreateProtector("BBONE.Secrets.v1");

    public string Protect(string value) => protector.Protect(value);

    public string Unprotect(string value) => protector.Unprotect(value);
}

// RFC 6238 TOTP, 6 digits / 30 seconds, +/- one step for clock skew.
public sealed class Totp : ITotp
{
    const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    public string NewSecret()
    {
        var bytes = RandomNumberGenerator.GetBytes(20);
        var output = new StringBuilder();
        int buffer = 0, bits = 0;
        foreach (var b in bytes)
        {
            buffer = (buffer << 8) | b;
            bits += 8;
            while (bits >= 5)
            {
                bits -= 5;
                output.Append(Alphabet[(buffer >> bits) & 31]);
            }
        }

        if (bits > 0)
        {
            output.Append(Alphabet[(buffer << (5 - bits)) & 31]);
        }

        return output.ToString();
    }

    static byte[] Decode(string secret)
    {
        var result = new List<byte>();
        int buffer = 0, bits = 0;
        foreach (var c in secret.TrimEnd('=').ToUpperInvariant())
        {
            var n = Alphabet.IndexOf(c);
            if (n < 0)
            {
                throw new FormatException("Invalid TOTP secret");
            }

            buffer = (buffer << 5) | n;
            bits += 5;
            if (bits >= 8)
            {
                bits -= 8;
                result.Add((byte)(buffer >> bits));
            }
        }

        return result.ToArray();
    }

    public bool Verify(string secret, string code, DateTimeOffset now)
    {
        if (code.Length != 6 || code.Any(c => c < '0' || c > '9'))
        {
            return false;
        }

        var step = now.ToUnixTimeSeconds() / 30;
        var key = Decode(secret);
        for (var offset = -1; offset <= 1; offset++)
        {
            var data = BitConverter.GetBytes(step + offset);
            if (BitConverter.IsLittleEndian)
            {
                Array.Reverse(data);
            }

            var hash = HMACSHA1.HashData(key, data);
            var index = hash[^1] & 15;
            var value = ((hash[index] & 127) << 24) | (hash[index + 1] << 16) | (hash[index + 2] << 8) | hash[index + 3];
            var expected = (value % 1_000_000).ToString("D6", System.Globalization.CultureInfo.InvariantCulture);
            if (CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(expected), Encoding.ASCII.GetBytes(code)))
            {
                return true;
            }
        }

        return false;
    }
}
