using System.Security.Cryptography;
using Kladero.VeraTag.OrchardCore.Core;
using Microsoft.AspNetCore.DataProtection;
using OrchardCore.Environment.Shell;

namespace Kladero.VeraTag.OrchardCore.Persistence;

public sealed class ProtectedSettings(IDataProtectionProvider provider, ShellSettings tenant)
{
    private readonly IDataProtector _protector = provider.CreateProtector("Kladero.VeraTag.OrchardCore", tenant.Name, "credentials-v1");

    public string Protect(string plain) => plain.Length == 0 ? "" : _protector.Protect(plain);

    public Result<string> Read(string cipher)
    {
        if (cipher.Length == 0) return new Result<string>.Success("");
        try { return new Result<string>.Success(_protector.Unprotect(cipher)); }
        catch (CryptographicException) { return new Result<string>.Failure(new DomainError("credential_failure", "The tenant credential cannot be decrypted. Reconnect the module.", 500)); }
    }
}
