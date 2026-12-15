using System.Net.Http;
using System.Text;

namespace x402dev.Services.Security;

/// <summary>
/// Reads an HTTP response body with a hard byte ceiling so a hostile target
/// cannot exhaust server memory by returning an unbounded payload.
/// </summary>
public static class BoundedContentReader
{
    public const int DefaultMaxBytes = 1024 * 1024;

    /// <summary>
    /// Returns the decoded body, or <c>null</c> when the body is larger than
    /// <paramref name="maxBytes"/>. The stream is read incrementally, so an
    /// oversized body is abandoned as soon as the ceiling is crossed.
    /// </summary>
    public static async Task<string?> ReadStringAsync(
        HttpContent content,
        int maxBytes = DefaultMaxBytes,
        CancellationToken cancellationToken = default)
    {
        if (content.Headers.ContentLength is long declared && declared > maxBytes)
            return null;

        await using var stream = await content.ReadAsStreamAsync(cancellationToken);
        using var buffer = new MemoryStream();
        var chunk = new byte[16 * 1024];
        int read;
        while ((read = await stream.ReadAsync(chunk, cancellationToken)) > 0)
        {
            if (buffer.Length + read > maxBytes) return null;
            buffer.Write(chunk, 0, read);
        }

        // Like HttpContent.ReadAsStringAsync: a byte order mark is never part of
        // the text, and it selects the encoding when no usable charset is declared.
        var data = buffer.GetBuffer().AsSpan(0, (int)buffer.Length);
        var encoding = ResolveEncoding(content.Headers.ContentType?.CharSet);
        if (encoding is null)
        {
            encoding = Encoding.UTF8;
            foreach (var candidate in BomEncodings)
            {
                if (data.StartsWith(candidate.Preamble))
                {
                    encoding = candidate;
                    break;
                }
            }
        }

        var preambleLength = data.StartsWith(encoding.Preamble) ? encoding.Preamble.Length : 0;
        return encoding.GetString(data[preambleLength..]);
    }

    // UTF-32 LE is checked before UTF-16 LE because its BOM (FF FE 00 00) starts with FF FE.
    private static readonly Encoding[] BomEncodings =
        [Encoding.UTF8, Encoding.UTF32, Encoding.Unicode, Encoding.BigEndianUnicode];

    private static Encoding? ResolveEncoding(string? charset)
    {
        if (string.IsNullOrWhiteSpace(charset)) return null;
        try
        {
            return Encoding.GetEncoding(charset.Trim('"', ' '));
        }
        catch (ArgumentException)
        {
            return null;
        }
        catch (NotSupportedException)
        {
            return null;
        }
    }
}
