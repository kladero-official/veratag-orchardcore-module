namespace Kladero.VeraTag.OrchardCore.Frontend;

public static class HtmlInsertion
{
    public static (int Head, int Body) FindClosingTags(string html)
    {
        var head = -1;
        var body = -1;
        var index = 0;
        string? raw = null;
        while (index < html.Length)
        {
            if (raw is not null)
            {
                var close = html.IndexOf("</" + raw, index, StringComparison.OrdinalIgnoreCase);
                if (close < 0) break;
                index = close;
                raw = null;
            }
            var start = html.IndexOf('<', index);
            if (start < 0) break;
            if (html.AsSpan(start).StartsWith("<!--", StringComparison.Ordinal))
            {
                var end = html.IndexOf("-->", start + 4, StringComparison.Ordinal);
                if (end < 0) break;
                index = end + 3;
                continue;
            }
            var cursor = start + 1;
            var closing = cursor < html.Length && html[cursor] == '/';
            if (closing) cursor++;
            var nameStart = cursor;
            while (cursor < html.Length && char.IsAsciiLetterOrDigit(html[cursor])) cursor++;
            var name = html[nameStart..cursor];
            if (name.Length == 0) { index = start + 1; continue; }
            var boundary = cursor < html.Length && (char.IsWhiteSpace(html[cursor]) || html[cursor] is '>' or '/');
            char quote = '\0';
            for (; cursor < html.Length; cursor++)
            {
                var ch = html[cursor];
                if (quote != '\0') { if (ch == quote) quote = '\0'; continue; }
                if (ch is '\'' or '"') quote = ch;
                else if (ch == '>') break;
            }
            if (cursor >= html.Length) break;
            index = cursor + 1;
            if (!boundary) continue;
            if (closing && name.Equals("head", StringComparison.OrdinalIgnoreCase) && head < 0) head = start;
            if (closing && name.Equals("body", StringComparison.OrdinalIgnoreCase) && body < 0) body = start;
            if (!closing && (name.Equals("script", StringComparison.OrdinalIgnoreCase) || name.Equals("style", StringComparison.OrdinalIgnoreCase) || name.Equals("textarea", StringComparison.OrdinalIgnoreCase) || name.Equals("title", StringComparison.OrdinalIgnoreCase))) raw = name;
        }
        return (head, body);
    }
}
