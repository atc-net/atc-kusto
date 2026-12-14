namespace Atc.Kusto.Tests.Extensions;

public sealed class ClientRequestPropertiesExtensionsTests
{
    [Fact]
    public void SetQueryOptions_WithProgressiveEnabled_SetsProgressiveFlag()
    {
        // Arrange
        var props = new ClientRequestProperties();
        var options = new AtcStreamingQueryOptions { ProgressiveEnabled = true };

        // Act
        props.SetQueryOptions(options);

        // Assert
        Assert.True(props.TryGetOptionValue(ClientRequestProperties.OptionResultsProgressiveEnabled, out bool value));
        Assert.True(value);
    }

    [Fact]
    public void SetQueryOptions_WithDefaultStreamingOptions_LeavesProgressiveModeOff()
    {
        // Arrange
        var props = new ClientRequestProperties();
        var options = new AtcStreamingQueryOptions();

        // Act
        props.SetQueryOptions(options);

        // Assert
        Assert.False(options.ProgressiveEnabled);
        Assert.False(props.TryGetOptionValue(ClientRequestProperties.OptionResultsProgressiveEnabled, out bool _));
    }

    [Fact]
    public void SetQueryOptions_WithBaseOptions_SetsTakeAndTruncationOptions()
    {
        // Arrange
        var props = new ClientRequestProperties();
        var options = new AtcQueryOptions
        {
            QueryTakeMaxRecords = 123,
            NoTruncation = true,
            TruncationMaxRecords = 999,
            TruncationMaxSize = 2048,
        };

        // Act
        props.SetQueryOptions(options);

        // Assert
        Assert.True(props.TryGetOptionValue<int>(ClientRequestProperties.OptionTakeMaxRecords, out var takeMaxRecords));
        Assert.Equal(123, takeMaxRecords);

        Assert.True(props.TryGetOptionValue<bool>(ClientRequestProperties.OptionNoTruncation, out var noTruncation));
        Assert.True(noTruncation);

        Assert.True(props.TryGetOptionValue<int>(ClientRequestProperties.OptionTruncationMaxRecords, out var truncationMaxRecords));
        Assert.Equal(999, truncationMaxRecords);

        Assert.True(props.TryGetOptionValue<int>(ClientRequestProperties.OptionTruncationMaxSize, out var truncationMaxSize));
        Assert.Equal(2048, truncationMaxSize);
    }

    [Fact]
    public void SetCommandOptions_WithOptions_SetsServerTimeoutAndQueryParameterLogging()
    {
        // Arrange
        var props = new ClientRequestProperties();
        var options = new AtcCommandOptions
        {
            CommandTimeout = TimeSpan.FromMinutes(30),
            LogQueryParameters = true,
        };

        // Act
        props.SetCommandOptions(options);

        // Assert
        Assert.True(props.TryGetOptionValue<TimeSpan>(ClientRequestProperties.OptionServerTimeout, out var serverTimeout));
        Assert.Equal(TimeSpan.FromMinutes(30), serverTimeout);

        Assert.True(props.TryGetOptionValue<bool>(ClientRequestProperties.OptionQueryLogQueryParameters, out var logQueryParameters));
        Assert.True(logQueryParameters);
    }

    [Fact]
    public void SetCommandOptions_WithDefaultOptions_SetsNoOptions()
    {
        // Arrange
        var props = new ClientRequestProperties();

        // Act
        props.SetCommandOptions(new AtcCommandOptions());

        // Assert
        Assert.False(props.HasOption(ClientRequestProperties.OptionServerTimeout));
        Assert.False(props.HasOption(ClientRequestProperties.OptionQueryLogQueryParameters));
    }
}