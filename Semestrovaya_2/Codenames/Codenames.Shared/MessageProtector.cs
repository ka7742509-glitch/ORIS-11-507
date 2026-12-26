using System.Security.Cryptography;
using System.Text;

namespace Codenames.Shared;

public static class MessageProtector
{
    private static readonly byte[] Key = SHA256.HashData(Encoding.UTF8.GetBytes("codenames-study-key"));
    private static readonly byte[] IV = SHA256.HashData(Encoding.UTF8.GetBytes("codenames-study-iv")).AsSpan(0, 16).ToArray();

    public static string Encrypt(string plain)
    {
        using var aes = Aes.Create();
        aes.Key = Key;
        aes.IV = IV;
        using var enc = aes.CreateEncryptor();
        byte[] data = Encoding.UTF8.GetBytes(plain ?? string.Empty);
        return Convert.ToBase64String(enc.TransformFinalBlock(data, 0, data.Length));
    }

    public static string Decrypt(string cipherText)
    {
        if (string.IsNullOrWhiteSpace(cipherText))
        {
            throw new CryptographicException("Пустое сообщение.");
        }

        byte[] data;

        try
        {
            data = Convert.FromBase64String(cipherText);
        }
        catch (FormatException ex)
        {
            throw new CryptographicException("Сообщение не является строкой Base64.", ex);
        }

        try
        {
            using var aes = Aes.Create();
            aes.Key = Key;
            aes.IV = IV;
            using var dec = aes.CreateDecryptor();
            return Encoding.UTF8.GetString(dec.TransformFinalBlock(data, 0, data.Length));
        }
        catch (CryptographicException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new CryptographicException("Сообщение повреждено.", ex);
        }
    }
}