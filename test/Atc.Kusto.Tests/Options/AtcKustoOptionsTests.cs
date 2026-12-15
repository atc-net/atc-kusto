namespace Atc.Kusto.Tests.Options;

public sealed class AtcKustoOptionsTests
{
    [Fact]
    public void DefaultIngestionMode_Defaults_To_ManagedStreaming()
        => new AtcKustoOptions().DefaultIngestionMode.Should().Be(IngestionMode.ManagedStreaming);

    [Fact]
    public void SerializerOptions_Defaults_To_CamelCase_Names_And_Case_Insensitive_Reading()
    {
        // Act
        var serializerOptions = new AtcKustoOptions().SerializerOptions;

        // Assert
        serializerOptions.PropertyNamingPolicy.Should().Be(JsonNamingPolicy.CamelCase);
        serializerOptions.PropertyNameCaseInsensitive.Should().BeTrue();
        serializerOptions.Converters.Should().ContainSingle(c => c is KustoBooleanJsonConverter);
        serializerOptions.Converters.Should().ContainSingle(c => c is KustoDateOnlyJsonConverter);
    }

    [Fact]
    public void SerializerOptions_Is_A_Separate_Instance_For_Each_Connection()
        => new AtcKustoOptions().SerializerOptions.Should().NotBeSameAs(new AtcKustoOptions().SerializerOptions);

    [Fact]
    public void ConfigureSerializerOptions_Changes_The_Settings_And_Keeps_The_Other_Defaults()
    {
        // Arrange
        var options = new AtcKustoOptions();

        // Act
        var returned = options.ConfigureSerializerOptions(json => json.PropertyNamingPolicy = null);

        // Assert
        returned.Should().BeSameAs(options);
        options.SerializerOptions.PropertyNamingPolicy.Should().BeNull();
        options.SerializerOptions.PropertyNameCaseInsensitive.Should().BeTrue();
    }

    [Fact]
    public void ConvertEmptyNullableStringsToNull_Defaults_To_False()
        => new AtcKustoOptions().ConvertEmptyNullableStringsToNull.Should().BeFalse();

    [Fact]
    public void ConvertEmptyNullableStringsToNull_Can_Be_Turned_On_And_Off()
    {
        // Arrange
        var options = new AtcKustoOptions();

        // Act & Assert
        options.ConvertEmptyNullableStringsToNull = true;
        options.ConvertEmptyNullableStringsToNull.Should().BeTrue();

        options.ConvertEmptyNullableStringsToNull = false;
        options.ConvertEmptyNullableStringsToNull.Should().BeFalse();
    }

    [Fact]
    public void ConvertEmptyNullableStringsToNull_Is_Kept_When_The_Serializer_Settings_Are_Copied()
    {
        // Arrange
        var options = new AtcKustoOptions { ConvertEmptyNullableStringsToNull = true };

        // Act
        var copy = new JsonSerializerOptions(options.SerializerOptions);

        // Assert
        KustoNullableStringResults.IsEnabled(copy).Should().BeTrue();
    }

    [Fact]
    public void ConvertEmptyNullableStringsToNull_Cannot_Change_Once_The_Serializer_Settings_Are_Used()
    {
        // Arrange
        var options = new AtcKustoOptions();
        JsonSerializer.Serialize(1, options.SerializerOptions);

        // Act
        var act = () => options.ConvertEmptyNullableStringsToNull = true;

        // Assert
        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void PagedResultExpiration_Defaults_To_One_Hour()
        => new AtcKustoOptions().PagedResultExpiration.Should().Be(TimeSpan.FromHours(1));

    [Fact]
    public void IngestUploadContainers_Defaults_To_An_Empty_Mutable_List()
    {
        // Arrange
        var options = new AtcKustoOptions();

        // Act
        options.IngestUploadContainers.Add(new Uri("https://account.blob.core.windows.net/ingest"));

        // Assert
        options.IngestUploadContainers.Should().ContainSingle();
        new AtcKustoOptions().IngestUploadContainers.Should().BeEmpty();
    }
}