using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;

namespace LicenseManager.Web.Services;

public class FileStorageOptions
{
    public string RootPath { get; set; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CreatorVault", "PrivateStorage");
    public long MaxUploadBytes { get; set; } = 100L * 1024 * 1024;
}

public record StoredFile(string Key, string Name, long SizeBytes, string Sha256);

public interface IFileStorage
{
    Task<StoredFile> StoreAsync(Stream source, string fileName, CancellationToken ct = default);
    Stream? TryOpen(string key);
    Task<bool> VerifyAsync(string key, long length, string sha256, CancellationToken ct = default);
    void Delete(string key);
}

public class LocalFileStorage : IFileStorage
{
    private readonly string root;
    private readonly long max;
    public LocalFileStorage(IOptions<FileStorageOptions> options, IWebHostEnvironment env)
    {
        root = Path.GetFullPath(options.Value.RootPath);
        max = options.Value.MaxUploadBytes;
        string web = Path.GetFullPath(env.ContentRootPath).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (root.StartsWith(web, StringComparison.OrdinalIgnoreCase) || root.Equals(web.TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Private storage must be outside the application directory.");
        if (max is < 4 or > 100L * 1024 * 1024) throw new InvalidOperationException("The ZIP limit must be between 4 bytes and 100 MB.");
    }

    public async Task<StoredFile> StoreAsync(Stream source, string fileName, CancellationToken ct = default)
    {
        string name = Path.GetFileName(fileName.Replace('\\', '/'));
        name = new string(name.Where(ch => !char.IsControl(ch) && ch != '"' && ch != ';').ToArray());
        if (name.Length is < 5 or > 200 || !name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
            throw new BusinessException("Upload a ZIP with a filename of up to 200 characters.");
        Directory.CreateDirectory(root);
        string key = Guid.NewGuid().ToString("N") + ".zip";
        string temporary = Path.Combine(root, Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            long total = 0;
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            await using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None, 65536, true))
            {
                byte[] signature = new byte[4];
                int count = await source.ReadAtLeastAsync(signature, 4, throwOnEndOfStream: false, cancellationToken: ct);
                if (count != 4 || signature[0] != 0x50 || signature[1] != 0x4b ||
                    !((signature[2] == 3 && signature[3] == 4) || (signature[2] == 5 && signature[3] == 6) || (signature[2] == 7 && signature[3] == 8)))
                    throw new BusinessException("This file does not have a valid ZIP signature.");
                await output.WriteAsync(signature, ct); hash.AppendData(signature); total = 4;
                byte[] buffer = new byte[65536];
                int read;
                while ((read = await source.ReadAsync(buffer, ct)) > 0)
                {
                    total += read;
                    if (total > max) throw new BusinessException("The ZIP exceeds the upload limit.");
                    hash.AppendData(buffer, 0, read);
                    await output.WriteAsync(buffer.AsMemory(0, read), ct);
                }
                await output.FlushAsync(ct);
            }
            File.Move(temporary, Resolve(key), false);
            return new(key, name, total, Convert.ToHexStringLower(hash.GetHashAndReset()));
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }

    public Stream? TryOpen(string key)
    {
        try { return new FileStream(Resolve(key), FileMode.Open, FileAccess.Read, FileShare.Read, 65536, true); }
        catch (FileNotFoundException) { return null; }
        catch (DirectoryNotFoundException) { return null; }
    }

    public async Task<bool> VerifyAsync(string key, long length, string sha256, CancellationToken ct = default)
    {
        await using var stream = TryOpen(key);
        if (stream is null || stream.Length != length) return false;
        byte[] hash = await SHA256.HashDataAsync(stream, ct);
        return Convert.ToHexStringLower(hash) == sha256;
    }
    public void Delete(string key) => File.Delete(Resolve(key));
    private string Resolve(string key)
    {
        if (!Regex.IsMatch(key, "^[a-f0-9]{32}\\.zip$")) throw new BusinessException("Invalid storage identifier.");
        return Path.Combine(root, key);
    }
}
