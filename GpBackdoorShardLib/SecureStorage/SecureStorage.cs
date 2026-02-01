#pragma warning disable CA1416

using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using Serilog;

namespace GpBackdoorShardLib.SecureStorage;

/// <summary>
/// 跨平台密钥存储统一接口
/// </summary>
public interface IKeyStorage : IDisposable
{
    string StorageName { get; }
    Task StoreKeyAsync(string keyName, byte[] keyData);
    Task<byte[]> RetrieveKeyAsync(string keyName);
    Task<bool> DeleteKeyAsync(string keyName);
    Task<bool> ExistsAsync(string keyName);
    bool IsAvailable { get; }
}

/// <summary>
/// 主封装类：自动选择最佳存储方案
/// </summary>
public class CrossPlatformKeyStorage : IKeyStorage
{
    private readonly IKeyStorage _implementation;

    public string StorageName => _implementation.StorageName;
    public bool IsAvailable => _implementation.IsAvailable;

    /// <summary>
    /// 创建密钥存储实例
    /// </summary>
    /// <param name="appName">应用标识（用于隔离不同应用的密钥）</param>
    /// <param name="preferTpm">优先使用 TPM 2.0（如果可用）</param>
    public CrossPlatformKeyStorage(string appName = "SecureApp", bool preferTpm = false)
    {
        if (preferTpm && TpmStorage.IsTpmAvailable())
        {
            _implementation = new TpmStorage(appName);
        }
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            _implementation = new WindowsDpapiStorage(appName);
        }
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
        {
            _implementation = new MacOsKeychainStorage(appName);
        }
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            // Linux 优先尝试 Secret Service，回退到文件加密
            var secretService = new LinuxSecretServiceStorage(appName);
            _implementation = secretService.IsAvailable 
                ? secretService 
                : new FileBasedStorage(appName);
        }
        else
        {
            _implementation = new FileBasedStorage(appName);
        }
    }

    public Task StoreKeyAsync(string keyName, byte[] keyData) => 
        _implementation.StoreKeyAsync(keyName, keyData);

    public Task<byte[]> RetrieveKeyAsync(string keyName) => 
        _implementation.RetrieveKeyAsync(keyName);

    public Task<bool> DeleteKeyAsync(string keyName) => 
        _implementation.DeleteKeyAsync(keyName);

    public Task<bool> ExistsAsync(string keyName) => 
        _implementation.ExistsAsync(keyName);

    /// <summary>
    /// 生成新的加密密钥（256位）
    /// </summary>
    public static byte[] GenerateKey()
    {
        return RandomNumberGenerator.GetBytes(32);
    }

    /// <summary>
    /// 安全清除密钥内存
    /// </summary>
    public static void SecureClear(byte[]? data)
    {
        if (data != null)
        {
            CryptographicOperations.ZeroMemory(data);
        }
    }

    public void Dispose()
    {
        _implementation.Dispose();
        GC.SuppressFinalize(this);
    }
}

#region Windows DPAPI 实现

public class WindowsDpapiStorage : IKeyStorage
{
    private readonly string _storagePath;
    private readonly byte[] _entropy;

    public string StorageName => "Windows DPAPI";
    public bool IsAvailable => RuntimeInformation.IsOSPlatform(OSPlatform.Windows);

    public WindowsDpapiStorage(string appName)
    {
        _storagePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            appName, "keys");
        Directory.CreateDirectory(_storagePath);
            
        // 使用应用名派生额外熵（隔离不同应用）
        _entropy = SHA256.HashData(Encoding.UTF8.GetBytes(appName));
    }

    public Task StoreKeyAsync(string keyName, byte[] keyData)
    {
        if (!IsAvailable) throw new PlatformNotSupportedException();
            
        var filePath = GetFilePath(keyName);
        byte[] encrypted = ProtectedData.Protect(
            keyData, _entropy, DataProtectionScope.CurrentUser);
            
        return File.WriteAllBytesAsync(filePath, encrypted);
    }

    public async Task<byte[]> RetrieveKeyAsync(string keyName)
    {
        if (!IsAvailable) throw new PlatformNotSupportedException();
            
        var filePath = GetFilePath(keyName);
        if (!File.Exists(filePath)) return [];
            
        byte[] encrypted = await File.ReadAllBytesAsync(filePath);
        return ProtectedData.Unprotect(encrypted, _entropy, DataProtectionScope.CurrentUser);
    }

    public Task<bool> DeleteKeyAsync(string keyName)
    {
        var filePath = GetFilePath(keyName);
        if (File.Exists(filePath))
        {
            File.Delete(filePath);
            return Task.FromResult(true);
        }
        return Task.FromResult(false);
    }

    public Task<bool> ExistsAsync(string keyName) => 
        Task.FromResult(File.Exists(GetFilePath(keyName)));

    private string GetFilePath(string keyName) => 
        Path.Combine(_storagePath, $"{keyName}.key");

    public void Dispose() { }
}

#endregion

#region macOS Keychain 实现

public class MacOsKeychainStorage(string appName) : IKeyStorage
{
    public string StorageName => "macOS Keychain";
    public bool IsAvailable => RuntimeInformation.IsOSPlatform(OSPlatform.OSX);

    public Task StoreKeyAsync(string keyName, byte[] keyData)
    {
        if (!IsAvailable) throw new PlatformNotSupportedException();
            
        // 先删除已存在的项
        DeleteKeyAsync(keyName).Wait();
            
        var base64Data = Convert.ToBase64String(keyData);
        var script = $"security add-generic-password -a '{Environment.UserName}' " +
                     $"-s '{appName}.{keyName}' -w '{base64Data}' " +
                     $"-l '{keyName}' -U";
            
        ExecuteSecurityCommand(script);
        return Task.CompletedTask;
    }

    public Task<byte[]> RetrieveKeyAsync(string keyName)
    {
        if (!IsAvailable) throw new PlatformNotSupportedException();
            
        var script = $"security find-generic-password -a '{Environment.UserName}' " +
                     $"-s '{appName}.{keyName}' -w";
            
        try
        {
            var result = ExecuteSecurityCommand(script);
            if (string.IsNullOrEmpty(result)) return Task.FromResult<byte[]>([]);
                
            var key = Convert.FromBase64String(result.Trim());
            return Task.FromResult(key);
        }
        catch
        {
            return Task.FromResult<byte[]>([]);
        }
    }

    public Task<bool> DeleteKeyAsync(string keyName)
    {
        if (!IsAvailable) throw new PlatformNotSupportedException();
            
        var script = $"security delete-generic-password -a '{Environment.UserName}' " +
                     $"-s '{appName}.{keyName}'";
            
        try
        {
            ExecuteSecurityCommand(script);
            return Task.FromResult(true);
        }
        catch
        {
            return Task.FromResult(false);
        }
    }

    public async Task<bool> ExistsAsync(string keyName)
    {
        var result = await RetrieveKeyAsync(keyName);
        return result.Length != 0;
    }

    private string ExecuteSecurityCommand(string arguments)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "/usr/bin/security",
            Arguments = arguments,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
            
        using var proc = Process.Start(psi);
        proc?.WaitForExit();

        if (proc?.ExitCode == 0) return proc.StandardOutput.ReadToEnd();
        var error = proc?.StandardError.ReadToEnd();
        throw new InvalidOperationException($"Keychain error: {error}");
    }

    public void Dispose() { }
}

#endregion

#region Linux Secret Service 实现

public class LinuxSecretServiceStorage : IKeyStorage
{
    private readonly string _appName;

    public string StorageName => "Linux Secret Service";
    public bool IsAvailable { get; }

    public LinuxSecretServiceStorage(string appName)
    {
        _appName = appName;
        IsAvailable = RuntimeInformation.IsOSPlatform(OSPlatform.Linux) && 
                       CheckSecretToolAvailable();
    }

    public Task StoreKeyAsync(string keyName, byte[] keyData)
    {
        if (!IsAvailable) throw new PlatformNotSupportedException();
            
        var base64Data = Convert.ToBase64String(keyData);
        var label = $"{_appName}/{keyName}";
            
        // 使用 printf 管道输入避免命令行暴露密钥
        var script = $"printf '%s' '{base64Data}' | secret-tool store " +
                     $"--label='{label}' app {_appName} key {keyName}";
            
        ExecuteBashCommand(script);
        return Task.CompletedTask;
    }

    public Task<byte[]> RetrieveKeyAsync(string keyName)
    {
        if (!IsAvailable) throw new PlatformNotSupportedException();
            
        var script = $"secret-tool lookup app {_appName} key {keyName}";
        try
        {
            var result = ExecuteBashCommand(script);
            if (string.IsNullOrEmpty(result)) return Task.FromResult<byte[]>([]);
                
            return Task.FromResult(Convert.FromBase64String(result.Trim()));
        }
        catch
        {
            return Task.FromResult<byte[]>([]);
        }
    }

    public Task<bool> DeleteKeyAsync(string keyName)
    {
        if (!IsAvailable) throw new PlatformNotSupportedException();
            
        var script = $"secret-tool clear app {_appName} key {keyName}";
        try
        {
            ExecuteBashCommand(script);
            return Task.FromResult(true);
        }
        catch
        {
            return Task.FromResult(false);
        }
    }

    public async Task<bool> ExistsAsync(string keyName)
    {
        var result = await RetrieveKeyAsync(keyName);
        return result.Length != 0;
    }

    private bool CheckSecretToolAvailable()
    {
        try
        {
            ExecuteBashCommand("which secret-tool");
            return true;
        }
        catch
        {
            return false;
        }
    }

    private string ExecuteBashCommand(string command)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "/bin/bash",
            Arguments = $"-c \"{command.Replace("\"", "\\\"")}\"",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
            
        using var proc = Process.Start(psi);
        proc?.WaitForExit();

        if (proc?.ExitCode == 0) return proc.StandardOutput.ReadToEnd();
        var error = proc?.StandardError.ReadToEnd();
        throw new InvalidOperationException($"Secret Service error: {error}");
    }

    public void Dispose() { }
}

#endregion

#region 文件加密降级实现（跨平台通用）

public class FileBasedStorage : IKeyStorage
{
    private readonly string _storagePath;
    private readonly byte[] _masterKey;

    public string StorageName => "AES-256-GCM File";
    public bool IsAvailable => true; // 始终可用

    public FileBasedStorage(string appName)
    {
        _storagePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            appName, "keys");
        Directory.CreateDirectory(_storagePath);
            
        // 初始化或加载主密钥
        _masterKey = InitializeMasterKey(appName);
            
        // 设置严格权限（Linux/macOS）
        if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            SetUnixPermissions();
        }
    }

    public async Task StoreKeyAsync(string keyName, byte[] keyData)
    {
        var filePath = GetFilePath(keyName);
            
        // 生成随机 IV
        byte[] nonce = RandomNumberGenerator.GetBytes(12);
        byte[] tag = new byte[16];
        byte[] cipher = new byte[keyData.Length];
            
        // AES-GCM 加密
        using (var aes = new AesGcm(_masterKey, 16))
        {
            aes.Encrypt(nonce, keyData, cipher, tag);
        }
            
        // 格式: [nonce(12)] + [tag(16)] + [cipher]
        await using var fs = new FileStream(filePath, FileMode.Create, FileAccess.Write);
        await fs.WriteAsync(nonce);
        await fs.WriteAsync(tag);
        await fs.WriteAsync(cipher);
            
        // 确保权限（仅所有者可读写）
        if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            File.SetUnixFileMode(filePath, 
                UnixFileMode.UserRead | UnixFileMode.UserWrite);
        }
    }

    public async Task<byte[]> RetrieveKeyAsync(string keyName)
    {
        var filePath = GetFilePath(keyName);
        if (!File.Exists(filePath)) return [];
            
        var data = await File.ReadAllBytesAsync(filePath);
        if (data.Length < 28) return []; // 无效文件
            
        var nonce = data.Take(12).ToArray();
        var tag = data.Skip(12).Take(16).ToArray();
        var cipher = data.Skip(28).ToArray();
        
        var plain = new byte[cipher.Length];
            
        try
        {
            using var aes = new AesGcm(_masterKey, 16);
            aes.Decrypt(nonce, cipher, tag, plain);
            return plain;
        }
        catch (CryptographicException)
        {
            // 解密失败（数据损坏或被篡改）
            return [];
        }
    }

    public Task<bool> DeleteKeyAsync(string keyName)
    {
        var filePath = GetFilePath(keyName);
        if (File.Exists(filePath))
        {
            // 安全删除：先覆盖再删除
            var fileInfo = new FileInfo(filePath);
            byte[] zeros = new byte[fileInfo.Length];
            File.WriteAllBytes(filePath, zeros);
            File.Delete(filePath);
            return Task.FromResult(true);
        }
        return Task.FromResult(false);
    }

    public Task<bool> ExistsAsync(string keyName) => 
        Task.FromResult(File.Exists(GetFilePath(keyName)));

    private byte[] InitializeMasterKey(string appName)
    {
        var masterKeyFile = Path.Combine(_storagePath, ".master");
            
        if (File.Exists(masterKeyFile))
        {
            // 读取并解密主密钥（使用基于机器/用户的派生密钥）
            var encrypted = File.ReadAllBytes(masterKeyFile);
            return UnprotectMasterKey(encrypted, appName);
        }
        else
        {
            // 生成新主密钥
            var key = RandomNumberGenerator.GetBytes(32);
            var encrypted = ProtectMasterKey(key, appName);
            File.WriteAllBytes(masterKeyFile, encrypted);
                
            if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                File.SetUnixFileMode(masterKeyFile, 
                    UnixFileMode.UserRead | UnixFileMode.UserWrite);
            }
                
            return key;
        }
    }

    private byte[] ProtectMasterKey(byte[] key, string appName)
    {
        // 使用平台特定方式保护主密钥
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            return ProtectedData.Protect(key, 
                Encoding.UTF8.GetBytes(appName), 
                DataProtectionScope.CurrentUser);
        }

        // Linux/macOS: 使用 PBKDF2 + 机器标识派生密钥
        var salt = SHA256.HashData(Encoding.UTF8.GetBytes(appName));
        var machineId = GetMachineIdentifier();
                
        var derivedKey = Rfc2898DeriveBytes.Pbkdf2(machineId, salt, 100000, HashAlgorithmName.SHA256, 32);
        return AesEncrypt(key, derivedKey);
    }

    private byte[] UnprotectMasterKey(byte[] encrypted, string appName)
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            return ProtectedData.Unprotect(encrypted, 
                Encoding.UTF8.GetBytes(appName), 
                DataProtectionScope.CurrentUser);
        }
        else
        {
            var salt = SHA256.HashData(Encoding.UTF8.GetBytes(appName));
            var machineId = GetMachineIdentifier();
                
            var derivedKey = Rfc2898DeriveBytes.Pbkdf2(machineId, salt, 100000, HashAlgorithmName.SHA256, 32);
            return AesDecrypt(encrypted, derivedKey);
        }
    }

    private string GetMachineIdentifier()
    {
        // 组合多个系统标识增加唯一性
        var id = $"{Environment.MachineName}-{Environment.UserName}";
            
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            try
            {
                var machineId = File.ReadAllText("/etc/machine-id").Trim();
                id += $"-{machineId}";
            }
            catch (Exception e)
            {
                Log.Error(e, "Error reading machine identifier.");
            }
        }
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "system_profiler",
                    Arguments = "SPHardwareDataType | grep Serial",
                    RedirectStandardOutput = true,
                    UseShellExecute = false
                };
                using var proc = Process.Start(psi);
                id += $"-{proc?.StandardOutput.ReadToEnd()}";
            }
            catch (Exception e)
            {
                Log.Error(e, "Error reading machine identifier.");
            }
        }
            
        return id;
    }

    private byte[] AesEncrypt(byte[] data, byte[] key)
    {
        byte[] nonce = RandomNumberGenerator.GetBytes(12);
        byte[] tag = new byte[16];
        byte[] cipher = new byte[data.Length];
            
        using (var aes = new AesGcm(key, 16))
        {
            aes.Encrypt(nonce, data, cipher, tag);
        }
            
        return nonce.Concat(tag).Concat(cipher).ToArray();
    }

    private byte[] AesDecrypt(byte[] data, byte[] key)
    {
        var nonce = data.Take(12).ToArray();
        var tag = data.Skip(12).Take(16).ToArray();
        var cipher = data.Skip(28).ToArray();
            
        var plain = new byte[cipher.Length];
        using var aes = new AesGcm(key, 16);
        aes.Decrypt(nonce, cipher, tag, plain);
        return plain;
    }

    private void SetUnixPermissions()
    {
        try
        {
            File.SetUnixFileMode(_storagePath, 
                UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
        catch { /* 忽略旧系统不支持的情况 */ }
    }

    private string GetFilePath(string keyName) => 
        Path.Combine(_storagePath, $"{keyName}.enc");

    public void Dispose()
    {
        CryptographicOperations.ZeroMemory(_masterKey);
    }
}

#endregion

#region TPM 2.0 实现（可选增强）

public class TpmStorage : IKeyStorage
{
    private readonly string _appName;
    private dynamic? _tpm;
        
    public string StorageName => "TPM 2.0";
    public bool IsAvailable => CheckTpmAvailability();

    public TpmStorage(string appName)
    {
        _appName = appName;
        InitializeTpm();
    }

    public static bool IsTpmAvailable()
    {
        try
        {
            // 反射检查 TSS.MSR 是否可用及 TPM 是否存在
            var tpmType = Type.GetType("Tpm2Lib.Tpm2, Microsoft.TSS");
            if (tpmType == null) return false;
                
            // 尝试连接
            dynamic? tpm = Activator.CreateInstance(tpmType, Activator.CreateInstance(Type.GetType("Tpm2Lib.TpmDevice, Microsoft.TSS")!));
            tpm?.Dispose();
            return true;
        }
        catch
        {
            return false;
        }
    }

    private bool CheckTpmAvailability() => IsTpmAvailable();

    private void InitializeTpm()
    {
        if (!IsAvailable) return;
            
        var tpmType = Type.GetType("Tpm2Lib.Tpm2, Microsoft.TSS");
        var deviceType = Type.GetType("Tpm2Lib.TpmDevice, Microsoft.TSS");
        var getDefault = deviceType?.GetMethod("GetDefaultDevice");
        var device = getDefault?.Invoke(null, null);
            
        _tpm = Activator.CreateInstance(tpmType!, device);
    }

    public Task StoreKeyAsync(string keyName, byte[] keyData)
    {
        if (!IsAvailable) throw new PlatformNotSupportedException();
            
        // 使用 TPM 密封数据（绑定到 PCR）
        // 注意：需要安装 Microsoft.TSS 包才能使用完整功能
        // 此处为简化示例，实际实现需调用 TSS.MSR API
            
        var sealedPath = GetSealedPath(keyName);
        // 实际实现: _tpm.Seal(keyData, pcrSelection);
            
        return File.WriteAllBytesAsync(sealedPath, keyData); // 占位
    }

    public Task<byte[]> RetrieveKeyAsync(string keyName)
    {
        if (!IsAvailable) return Task.FromResult<byte[]>([]);
            
        // 实际实现需调用 _tpm.Unseal()
        return Task.FromResult<byte[]>([]);
    }

    public Task<bool> DeleteKeyAsync(string keyName)
    {
        var path = GetSealedPath(keyName);
        if (File.Exists(path))
        {
            File.Delete(path);
            return Task.FromResult(true);
        }
        return Task.FromResult(false);
    }

    public Task<bool> ExistsAsync(string keyName) => 
        Task.FromResult(File.Exists(GetSealedPath(keyName)));

    private string GetSealedPath(string keyName) => 
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            _appName, "tpm", $"{keyName}.sealed");

    public void Dispose()
    {
        (_tpm as IDisposable)?.Dispose();
    }
}

#endregion