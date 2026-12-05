using System.Collections.Immutable;
using System.Security.Cryptography;
using Kladero.VeraTag.OrchardCore.Core;
using Kladero.VeraTag.OrchardCore.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using OrchardCore.Environment.Shell;

namespace Kladero.VeraTag.OrchardCore.Frontend;

public sealed class RendererFileStore(IOptions<ShellOptions> options, ShellSettings tenant, StateRepository repository)
{
    public string Root => Path.Combine(options.Value.ShellsApplicationDataPath, options.Value.ShellsContainerName, tenant.Name, "vera-tag-renderers");

    public void EnsureDirectory()
    {
        var root = Directory.CreateDirectory(Root);
        if ((root.Attributes & FileAttributes.ReparsePoint) != 0) throw WireDecoder.Invalid("Renderer directory is not a regular directory.");
    }

    public Result<bool> ProbeStorage(bool createDirectory)
    {
        try
        {
            if (createDirectory) EnsureDirectory();
            if (!Directory.Exists(Root)) return new Result<bool>.Failure(StorageError("Renderer storage directory has not been created."));
            EnsureDirectory();
            var name = Guid.NewGuid().ToString("N");
            var initial = Path.Combine(Root, name + ".probe");
            var renamed = Path.Combine(Root, name + ".verified");
            try
            {
                using (var stream = new FileStream(initial, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    stream.WriteByte(0x56);
                    stream.Flush(true);
                }
                File.Move(initial, renamed);
                using (var stream = new FileStream(renamed, FileMode.Open, FileAccess.Read, FileShare.Read))
                    if (stream.ReadByte() != 0x56 || stream.ReadByte() != -1) return new Result<bool>.Failure(StorageError("Renderer storage probe returned unexpected bytes."));
                File.Delete(renamed);
                return new Result<bool>.Success(true);
            }
            finally
            {
                if (File.Exists(initial)) File.Delete(initial);
                if (File.Exists(renamed)) File.Delete(renamed);
            }
        }
        catch (IOException) { return new Result<bool>.Failure(StorageError("Renderer storage write, rename or delete failed.")); }
        catch (UnauthorizedAccessException) { return new Result<bool>.Failure(StorageError("Renderer storage is not writable.")); }
        catch (DomainException error) { return new Result<bool>.Failure(error.Error); }
    }

    private static bool IsDigest(string digest) => digest.Length == 64 && digest.All(ch => ch is >= '0' and <= '9' or >= 'a' and <= 'f');

    private string Resolve(RenderRequirement required, string digest)
    {
        WireDecoder.DecodeRenderRequirement(WireDecoder.Require(WireDecoder.Decode(WireJson.Encode(required), WireDecoder.Object)));
        if (!IsDigest(digest)) throw WireDecoder.Invalid("Invalid renderer storage digest.");
        var root = Path.GetFullPath(Root);
        var versionDirectory = Path.Combine(root, required.ScriptReleaseVersion);
        var directory = Path.Combine(versionDirectory, digest);
        var path = Path.GetFullPath(Path.Combine(directory, required.FileName));
        if (!path.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal)) throw WireDecoder.Invalid("Invalid renderer storage path.");
        foreach (var candidate in new[] { root, versionDirectory, directory, path })
            if ((Directory.Exists(candidate) || File.Exists(candidate)) && (File.GetAttributes(candidate) & FileAttributes.ReparsePoint) != 0)
                throw WireDecoder.Invalid("Unsafe renderer storage path.");
        return path;
    }

    private static string Digest(ReadOnlySpan<byte> bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));

    public async Task<Result<RendererFile>> WriteAsync(RenderRequirement required, ReadOnlyMemory<byte> bytes, CancellationToken ct)
    {
        if (bytes.IsEmpty || bytes.Length > 1_048_576 || IsBlank(bytes.Span)) return new Result<RendererFile>.Failure(StorageError("Invalid render script body."));
        string? temporary = null;
        var digest = Digest(bytes.Span);
        try
        {
            var path = Resolve(required, digest);
            var directory = Path.GetDirectoryName(path) ?? throw WireDecoder.Invalid("Invalid renderer directory.");
            temporary = Path.Combine(directory, Guid.NewGuid().ToString("N") + ".tmp");
            EnsureDirectory();
            Directory.CreateDirectory(directory);
            if (File.Exists(path))
            {
                if (await ReadAsync(required, digest, ct).ConfigureAwait(false) is Result<byte[]>.Success) return new Result<RendererFile>.Success(new RendererFile(digest));
            }
            var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096, FileOptions.Asynchronous | FileOptions.WriteThrough);
            await using (stream.ConfigureAwait(false))
            {
                await stream.WriteAsync(bytes, ct).ConfigureAwait(false);
                await stream.FlushAsync(ct).ConfigureAwait(false);
                stream.Flush(true);
            }
            File.Move(temporary, path, true);
            return new Result<RendererFile>.Success(new RendererFile(digest));
        }
        catch (IOException) { return new Result<RendererFile>.Failure(StorageError("Unable to write the renderer file.")); }
        catch (UnauthorizedAccessException) { return new Result<RendererFile>.Failure(StorageError("Renderer storage is not writable.")); }
        catch (DomainException error) { return new Result<RendererFile>.Failure(error.Error); }
        finally { if (temporary is not null && File.Exists(temporary)) File.Delete(temporary); }
    }

    public async Task<Result<byte[]>> ReadAsync(RenderRequirement required, string digest, CancellationToken ct)
    {
        try
        {
            var path = Resolve(required, digest);
            var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, FileOptions.Asynchronous | FileOptions.SequentialScan);
            await using var disposal = stream.ConfigureAwait(false);
            if (stream.Length is <= 0 or > 1_048_576) return new Result<byte[]>.Failure(StorageError("Invalid cached renderer size."));
            var bytes = new byte[checked((int)stream.Length)];
            await stream.ReadExactlyAsync(bytes, ct).ConfigureAwait(false);
            if (stream.ReadByte() != -1 || Digest(bytes) != digest) return new Result<byte[]>.Failure(StorageError("Renderer file digest mismatch."));
            return new Result<byte[]>.Success(bytes);
        }
        catch (FileNotFoundException) { return new Result<byte[]>.Failure(StorageError("Renderer file is missing.")); }
        catch (DirectoryNotFoundException) { return new Result<byte[]>.Failure(StorageError("Renderer file is missing.")); }
        catch (IOException) { return new Result<byte[]>.Failure(StorageError("Unable to read the renderer file.")); }
        catch (UnauthorizedAccessException) { return new Result<byte[]>.Failure(StorageError("Renderer storage is not readable.")); }
        catch (DomainException error) { return new Result<byte[]>.Failure(error.Error); }
    }

    public async Task<ImmutableArray<string>> ActiveUrlsAsync(ImmutableArray<RenderRequirement> requirements, PathString pathBase, CancellationToken ct)
    {
        var state = await repository.ReadSettingsAsync(ct).ConfigureAwait(false);
        var urls = ImmutableArray.CreateBuilder<string>();
        if (state.Snapshot is null) return [];
        foreach (var required in requirements.Distinct())
        {
            if (!state.RenderStatuses.TryGetValue(required.FileName, out var status) || status.CachedVersion != required.ScriptReleaseVersion || status.RequiredVersion != required.ScriptReleaseVersion || !status.LastFetchOk || !state.RenderDigests.TryGetValue(required.FileName, out var digest)) continue;
            if (await ReadAsync(required, digest, ct).ConfigureAwait(false) is Result<byte[]>.Success)
                urls.Add($"{pathBase}/veratag/v1/render-scripts/{Uri.EscapeDataString(required.ScriptReleaseVersion)}/{Uri.EscapeDataString(required.FileName)}?v={digest}");
        }
        return urls.ToImmutable();
    }

    public void RemoveUnused(IEnumerable<(RenderRequirement Requirement, string Digest)> keep)
    {
        if (!Directory.Exists(Root)) return;
        EnsureDirectory();
        var allowed = keep.Select(item => Resolve(item.Requirement, item.Digest)).ToHashSet(StringComparer.Ordinal);
        foreach (var version in Directory.EnumerateDirectories(Root))
        {
            if ((File.GetAttributes(version) & FileAttributes.ReparsePoint) != 0) continue;
            foreach (var directory in Directory.EnumerateDirectories(version))
            {
                if (!IsDigest(Path.GetFileName(directory)) || (File.GetAttributes(directory) & FileAttributes.ReparsePoint) != 0) continue;
                foreach (var file in Directory.EnumerateFiles(directory))
                    if (file.EndsWith(".js", StringComparison.Ordinal) && !allowed.Contains(file) && (File.GetAttributes(file) & FileAttributes.ReparsePoint) == 0) File.Delete(file);
                if (!Directory.EnumerateFileSystemEntries(directory).Any()) Directory.Delete(directory);
            }
            if (!Directory.EnumerateFileSystemEntries(version).Any()) Directory.Delete(version);
        }
    }

    private static bool IsBlank(ReadOnlySpan<byte> bytes)
    {
        foreach (var value in bytes)
            if (value is not (9 or 10 or 11 or 13 or 32 or 0)) return false;
        return true;
    }

    private static DomainError StorageError(string message) => new("renderer_storage_failure", message, 500);
}
