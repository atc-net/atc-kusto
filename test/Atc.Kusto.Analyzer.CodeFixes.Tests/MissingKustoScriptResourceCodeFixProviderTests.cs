namespace Atc.Kusto.Analyzer.CodeFixes.Tests;

public class MissingKustoScriptResourceCodeFixProviderTests
{
    [Fact]
    public async Task CodeFixProvider_FixesOnlyATCK301()
    {
        var codeFixProvider = new MissingKustoScriptResourceCodeFixProvider();
        var fixableIds = codeFixProvider.FixableDiagnosticIds;

        Assert.Single(fixableIds);
        Assert.Equal("ATCK301", fixableIds[0]);
    }

    [Fact]
    public async Task CodeFixProvider_HasFixAllProvider()
    {
        var codeFixProvider = new MissingKustoScriptResourceCodeFixProvider();
        var fixAllProvider = codeFixProvider.GetFixAllProvider();

        Assert.NotNull(fixAllProvider);
    }
}