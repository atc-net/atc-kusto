namespace Atc.Kusto.Analyzer.Tests;

/// <summary>
/// The analyzer can't reference Atc.Kusto, so it finds the types by name. These tests fail when a type
/// is renamed in the library but not in <see cref="Constants"/>, which would silently turn the rules off.
/// </summary>
public sealed class ConstantsTests
{
    [Fact]
    public void Base_Class_Names_Match_The_Library()
    {
        // Assert
        Constants.KustoScriptBaseClassName.Should().Be(nameof(KustoScript));
        Constants.KustoCommandBaseClassName.Should().Be(nameof(KustoCommand));
        Constants.KustoCommandBaseClassName.Should().Be(nameof(KustoCommand<int>));
        Constants.KustoQueryBaseClassName.Should().Be(nameof(KustoQuery<int>));
        Constants.KustoStreamingQueryBaseClassName.Should().Be(nameof(KustoStreamingQuery<int>));
    }

    [Fact]
    public void Method_Names_Match_The_Library()
    {
        // Assert
        Constants.GetQueryTextMethodName.Should().Be(nameof(KustoScript.GetQueryText));
    }
}