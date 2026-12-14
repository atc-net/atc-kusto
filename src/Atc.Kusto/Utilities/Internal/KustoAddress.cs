namespace Atc.Kusto.Utilities.Internal;

/// <summary>
/// Helpers for a Kusto cluster address.
/// </summary>
internal static class KustoAddress
{
    /// <summary>
    /// Tells whether <paramref name="address"/> uses the <c>http</c> scheme.
    /// </summary>
    /// <param name="address">A cluster address, e.g. <c>http://localhost:8080</c>.</param>
    /// <returns><see langword="true"/> for an <c>http://</c> address; otherwise <see langword="false"/>.</returns>
    public static bool IsHttp(Uri? address)
        => address?.Scheme == Uri.UriSchemeHttp; // Uri lowercases the scheme

    /// <summary>
    /// Tells whether <paramref name="address"/> is an absolute address with the <c>http</c> scheme.
    /// </summary>
    /// <param name="address">A cluster address or connection-string data source, e.g. <c>http://localhost:8080</c>.</param>
    /// <returns><see langword="true"/> for an <c>http://</c> address; otherwise <see langword="false"/>.</returns>
    public static bool IsHttp(string? address)
        => Uri.TryCreate(address, UriKind.Absolute, out var uri) &&
           IsHttp(uri);
}