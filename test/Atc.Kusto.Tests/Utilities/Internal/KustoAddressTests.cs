namespace Atc.Kusto.Tests.Utilities.Internal;

public sealed class KustoAddressTests
{
    [Theory]
    [InlineData("http://localhost:8080", true)]
    [InlineData("http://kusto:8080/", true)]
    [InlineData("HTTP://LOCALHOST:8080", true)]
    [InlineData("https://example.kusto.windows.net", false)]
    [InlineData("grpc://localhost:8080", false)]
    [InlineData("localhost:8080", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsHttp_Is_True_Only_For_The_Http_Scheme(
        string? address,
        bool expected)
    {
        // Act
        var actual = KustoAddress.IsHttp(address);

        // Assert
        actual.Should().Be(expected);
    }

    [Theory]
    [InlineData("http://localhost:8080", true)]
    [InlineData("HTTP://LOCALHOST:8080", true)]
    [InlineData("https://example.kusto.windows.net", false)]
    [InlineData("grpc://localhost:8080", false)]
    public void IsHttp_For_A_Uri_Is_True_Only_For_The_Http_Scheme(
        string address,
        bool expected)
    {
        // Arrange
        var uri = new Uri(address);

        // Act
        var actual = KustoAddress.IsHttp(uri);

        // Assert
        actual.Should().Be(expected);
    }

    [Fact]
    public void IsHttp_For_A_Null_Uri_Is_False()
    {
        // Act
        var actual = KustoAddress.IsHttp((Uri?)null);

        // Assert
        actual.Should().BeFalse();
    }
}