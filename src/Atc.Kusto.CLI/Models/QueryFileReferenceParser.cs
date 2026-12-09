namespace Atc.Kusto.CLI.Models;

/// <summary>
/// Parses file references in the format "path:start-end" into
/// <see cref="QueryFileReference"/> values, handling Windows drive letters.
/// </summary>
public static partial class QueryFileReferenceParser
{
    /// <summary>
    /// Parses a file reference string that may contain a line range suffix.
    /// </summary>
    /// <param name="fileReference">The file reference string (e.g. "query.kql:5-10").</param>
    /// <returns>A parsed file reference with optional line range.</returns>
    /// <exception cref="ArgumentException">Thrown when the line range syntax is invalid.</exception>
    public static QueryFileReference Parse(string fileReference)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileReference);

        return TryParse(fileReference, out var result, out var error)
            ? result
            : throw new ArgumentException(error, nameof(fileReference));
    }

    /// <summary>
    /// Tries to parse a file reference string that may contain a line range suffix.
    /// </summary>
    /// <param name="fileReference">The file reference string (e.g. "query.kql:5-10"), as given with <c>--file</c>.</param>
    /// <param name="result">The parsed file reference with optional line range.</param>
    /// <param name="error">Why the reference is invalid, naming the <c>--file</c> option; <see langword="null"/> when it is valid.</param>
    /// <returns><see langword="true"/> when the reference is valid; otherwise <see langword="false"/>.</returns>
    public static bool TryParse(
        string? fileReference,
        out QueryFileReference result,
        [NotNullWhen(false)] out string? error)
    {
        result = default;
        error = null;

        if (string.IsNullOrWhiteSpace(fileReference))
        {
            error = "--file is not set.";
            return false;
        }

        var trimmed = fileReference.Trim();
        var colonIndex = trimmed.LastIndexOf(':');

        if (colonIndex < 0 || IsWindowsDriveSeparator(trimmed, colonIndex))
        {
            result = new QueryFileReference(trimmed, null);
            return true;
        }

        var filePath = trimmed[..colonIndex];
        if (string.IsNullOrWhiteSpace(filePath))
        {
            error = "--file path cannot be empty.";
            return false;
        }

        var rangeText = trimmed[(colonIndex + 1)..];
        var match = LineRangePattern().Match(rangeText);
        if (!match.Success)
        {
            error = $"--file range '{rangeText}' is invalid. Use '<path>:<start>-<end>'.";
            return false;
        }

        if (!int.TryParse(match.Groups["start"].Value, out var startLine) ||
            !int.TryParse(match.Groups["end"].Value, out var endLine) ||
            startLine <= 0 ||
            endLine <= 0)
        {
            error = "--file line numbers must be positive integers.";
            return false;
        }

        if (endLine < startLine)
        {
            error = $"--file range '{rangeText}' is invalid. The end line must be greater than or equal to the start line.";
            return false;
        }

        result = new QueryFileReference(filePath, new QueryLineRange(startLine, endLine));
        return true;
    }

    private static bool IsWindowsDriveSeparator(
        string reference,
        int colonIndex)
        => colonIndex == 1 &&
           char.IsAsciiLetter(reference[0]) &&
           (OperatingSystem.IsWindows() ||
            (reference.Length > 2 &&
             (reference[2] == '\\' || reference[2] == '/')));

    [GeneratedRegex(
        @"^(?<start>-?\d+)-(?<end>-?\d+)$",
        RegexOptions.CultureInvariant,
        matchTimeoutMilliseconds: 1000)]
    private static partial Regex LineRangePattern();
}