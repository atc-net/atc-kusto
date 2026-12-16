namespace Atc.Kusto.Tests.Extensions.Internal;

public sealed class KustoScriptExtensionsTests
{
    public static TheoryData<object, string> CslValueTestData => new()
    {
        { true, "true" },
        { false, "false" },
        { 123, "123" },
        { 123L, "123" },
        { 123.12M, "decimal(123.12)" },
        { 123.12D, "123.12" },
        { new TimeSpan(1, 2, 3), "time(01:02:03)" },
        { new DateTime(1, 2, 3, 4, 5, 6, DateTimeKind.Utc), "datetime(0001-02-03T04:05:06.0000000Z)" },
        { new DateTimeOffset(1, 2, 3, 4, 5, 6, TimeSpan.Zero), "datetime(0001-02-03T04:05:06.0000000Z)" },
        { "string", "\"string\"" },
        { new Guid("11111111-2222-3333-4444-555555555555"), "guid(11111111-2222-3333-4444-555555555555)" },
        { new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { { "key", "value" } }, "dynamic({\"key\":\"value\"})" },
    };

    [Theory]
    [MemberAutoNSubstituteData(nameof(CslValueTestData))]
    public void GetClientRequestProperties_ShouldSetClientRequestIdAndCslParameters(
        object data,
        string cslRepresentationData,
        IKustoQuery<TestRecord> query,
        string[] parameterNames)
    {
        query
            .GetParameters()
            .Returns(parameterNames
                .ToDictionary(
                    n => n,
                    _ => data));

        var actual = query.GetClientRequestProperties();

        actual
            .Should()
            .NotBeNull();

        actual.ClientRequestId
            .Should()
            .NotBeNullOrEmpty();

        actual.Parameters
            .Should()
            .BeEquivalentTo(parameterNames
                .ToDictionary(
                    n => n,
                    _ => cslRepresentationData));
    }

    [Theory]
    [MemberAutoNSubstituteData(nameof(CslValueTestData))]
    public void GetCslParameters_Returns_The_Query_Parameters_As_Csl_Values(
        object data,
        string cslRepresentationData,
        IKustoQuery<TestRecord> query,
        string[] parameterNames)
    {
        query
            .GetParameters()
            .Returns(parameterNames
                .ToDictionary(
                    n => n,
                    _ => data));

        query
            .GetCslParameters()
            .Should()
            .BeEquivalentTo(parameterNames
                .ToDictionary(
                    n => n,
                    _ => cslRepresentationData));
    }

    [Theory]
    [MemberData(nameof(CslValueTestData))]
    public void GetCslValue_Returns_The_Csl_Literal_For_Each_Type(
        object input,
        string output)
        => KustoScriptExtensions
            .GetCslValue(input)
            .Should()
            .Be(output);

    [Theory]
    [InlineData("[\"a\",\"b\"]", "dynamic([\"a\", \"b\"])")]
    [InlineData("{\"id\":1,\"tags\":[true,null]}", "dynamic({\"id\":1, \"tags\":[true, null]})")]
    [InlineData("{\"day\":\"2026-01-01T00:00:00Z\"}", "dynamic({\"day\":\"2026-01-01T00:00:00Z\"})")]
    public void GetCslValue_Sends_The_Json_Of_A_Parsed_Value(
        string json,
        string expected)
    {
        // Arrange
        using var document = JsonDocument.Parse(json);
        var node = JsonNode.Parse(json)!;

        // Act & Assert
        KustoScriptExtensions.GetCslValue(document).Should().Be(expected);
        KustoScriptExtensions.GetCslValue(document.RootElement).Should().Be(expected);
        KustoScriptExtensions.GetCslValue(node).Should().Be(expected);
    }

    [Fact]
    public void GetCslValue_Sends_The_Json_Of_A_Parsed_Value_In_A_Record()
    {
        // Arrange
        using var document = JsonDocument.Parse("[\"a\"]");
        var value = new DynamicParameter(document.RootElement, JsonNode.Parse("{\"b\":2}"), CreatedAt: null);

        // Act
        var actual = KustoScriptExtensions.GetCslValue(value);

        // Assert
        actual.Should().Be("dynamic({\"Ids\":[\"a\"], \"Settings\":{\"b\":2}, \"CreatedAt\":null})");
    }

    [Fact]
    public void GetCslValue_Sends_A_DateTimeOffset_In_A_Collection_As_Utc()
    {
        // Arrange
        var value = new DateTimeOffset(2026, 1, 1, 2, 0, 0, TimeSpan.FromHours(2));

        // Act & Assert
        KustoScriptExtensions
            .GetCslValue(new List<DateTimeOffset> { value })
            .Should()
            .Be("dynamic([datetime(2026-01-01T00:00:00.0000000Z)])");

        KustoScriptExtensions
            .GetCslValue(new List<DateTimeOffset?> { value, null })
            .Should()
            .Be("dynamic([datetime(2026-01-01T00:00:00.0000000Z), null])");
    }

    [Fact]
    public void GetCslValue_Sends_A_DateTimeOffset_In_A_Record_As_Utc()
    {
        // Arrange
        using var document = JsonDocument.Parse("1");
        var value = new DynamicParameter(
            document.RootElement,
            Settings: null,
            CreatedAt: new DateTimeOffset(2026, 1, 1, 2, 0, 0, TimeSpan.FromHours(2)));

        // Act
        var actual = KustoScriptExtensions.GetCslValue(value);

        // Assert
        actual.Should().Be("dynamic({\"Ids\":1, \"Settings\":null, \"CreatedAt\":datetime(2026-01-01T00:00:00.0000000Z)})");
    }

    private sealed record DynamicParameter(
        JsonElement Ids,
        JsonNode? Settings,
        DateTimeOffset? CreatedAt);
}