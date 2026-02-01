using System.Security.Cryptography;
using Serilog;

namespace GpBackdoorShardLib.SecureStorage;

public static class AesEncryptionService
{
    // 生成 IV（12字节是 GCM 推荐值）
    private static byte[] GenerateNonce() => RandomNumberGenerator.GetBytes(12);

    public static (byte[] cipherText, byte[] nonce, byte[] tag) Encrypt(
        string plaintext, byte[] key)
    {
        var plainBytes = System.Text.Encoding.UTF8.GetBytes(plaintext);
        var nonce = GenerateNonce();
        var tag = new byte[16]; // 128位认证标签
        var cipherText = new byte[plainBytes.Length];

        using (var aes = new AesGcm(key, 16))
        {
            aes.Encrypt(nonce, plainBytes, cipherText, tag);
        }

        return (cipherText, nonce, tag);
    }

    public static string Decrypt(byte[] cipherText, byte[] nonce, byte[] tag, byte[] key)
    {
        var plainBytes = new byte[cipherText.Length];
        
        using (var aes = new AesGcm(key, 16))
        {
            aes.Decrypt(nonce, cipherText, tag, plainBytes);
        }

        return System.Text.Encoding.UTF8.GetString(plainBytes);
    }

    // 存储格式：nonce (12) + tag (16) + ciphertext (n) —— 顺序存储
    public static async Task SaveToFileAsync(string path, string content, byte[] key)
    {
        var (cipher, nonce, tag) = Encrypt(content, key);

        await using var fs = new FileStream(path, FileMode.Open);
        await fs.WriteAsync(nonce);    // 12 bytes
        await fs.WriteAsync(tag);      // 16 bytes
        await fs.WriteAsync(cipher);   // 剩余
    }

    public static async Task<string?> LoadFromFileAsync(string path, byte[] key)
    {
        try
        {
            var data = await File.ReadAllBytesAsync(path);
            if (data.Length < 28) throw new ArgumentException("Invalid encrypted file format");

            var nonce = data.Take(12).ToArray();
            var tag = data.Skip(12).Take(16).ToArray();
            var cipher = data.Skip(28).ToArray();

            return Decrypt(cipher, nonce, tag, key);
        }
        catch (Exception e)
        {
            Log.Error(e, "Failed to load encrypted file");
            return null;
        }
    }
}
