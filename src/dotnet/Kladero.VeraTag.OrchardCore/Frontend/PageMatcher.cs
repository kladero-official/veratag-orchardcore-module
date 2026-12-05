using Kladero.VeraTag.OrchardCore.Core;

namespace Kladero.VeraTag.OrchardCore.Frontend;

public static class PageMatcher
{
    public static Result<PageCandidates> Resolve(Uri configuredBase, string pathAndQuery)
    {
        if (!pathAndQuery.StartsWith('/') || pathAndQuery.StartsWith("//", StringComparison.Ordinal) || pathAndQuery.Contains('\\', StringComparison.Ordinal)) return new Result<PageCandidates>.Failure(new DomainError("invalid_page", "Invalid public page path.", 400));
        if (!Uri.TryCreate(configuredBase, pathAndQuery, out var page)) return new Result<PageCandidates>.Failure(new DomainError("invalid_page", "Invalid public page path.", 400));
        var origin = configuredBase.GetLeftPart(UriPartial.Authority);
        return new Result<PageCandidates>.Success(new PageCandidates(origin, page.AbsoluteUri, Normalize(page.AbsolutePath)));
    }

    public static bool Matches(PageCandidates page, string candidate)
    {
        candidate = candidate.Trim();
        if (candidate.Length == 0 || candidate.Contains('\\', StringComparison.Ordinal)) return false;
        if (candidate.StartsWith('/') && !candidate.StartsWith("//", StringComparison.Ordinal))
        {
            return Uri.TryCreate(new Uri(page.Site), candidate, out var relative) && Normalize(relative.AbsolutePath) == page.NormalizedPath;
        }
        if (!Uri.TryCreate(candidate, UriKind.Absolute, out var uri) || uri.UserInfo.Length != 0 || !string.Equals(uri.GetLeftPart(UriPartial.Authority), page.Site, StringComparison.OrdinalIgnoreCase)) return false;
        return Normalize(uri.AbsolutePath) == page.NormalizedPath;
    }

    private static string Normalize(string path) => path.TrimEnd('/');
}
