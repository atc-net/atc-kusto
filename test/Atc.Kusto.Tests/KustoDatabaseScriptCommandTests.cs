namespace Atc.Kusto.Tests;

public sealed class KustoDatabaseScriptCommandTests
{
    private const string Script = ".create-merge table T (x:long)";

    [Theory]
    [InlineData(KustoScriptErrorMode.ThrowOnErrors, ".execute database script with (ThrowOnErrors=true)\n<|\n" + Script)]
    [InlineData(KustoScriptErrorMode.StopOnFirstError, ".execute database script\n<|\n" + Script)]
    [InlineData(KustoScriptErrorMode.ContinueOnErrors, ".execute database script with (ContinueOnErrors=true)\n<|\n" + Script)]
    public void GetQueryText_Has_The_Property_For_The_Error_Mode(
        KustoScriptErrorMode errorMode,
        string expected)
    {
        // Act
        var actual = new KustoDatabaseScriptCommand(Script, errorMode).GetQueryText();

        // Assert
        actual.Should().Be(expected);
    }

    [Fact]
    public void The_Default_Error_Mode_Throws()
    {
        // Act
        var sut = new KustoDatabaseScriptCommand(Script);

        // Assert
        sut.ErrorMode.Should().Be(KustoScriptErrorMode.ThrowOnErrors);
    }

    [Fact]
    public void GetParameters_Is_Empty()
    {
        // Act
        var actual = new KustoDatabaseScriptCommand(Script).GetParameters();

        // Assert
        actual.Should().BeEmpty("the script is the command text, not a query parameter");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void GetQueryText_Throws_When_The_Script_Is_Empty(string? script)
    {
        // Arrange
        var sut = new KustoDatabaseScriptCommand(script!);

        // Act
        var act = sut.GetQueryText;

        // Assert
        act.Should().Throw<InvalidOperationException>().WithMessage("Script*");
    }

    [Fact]
    public void GetQueryText_Throws_When_The_Error_Mode_Is_Undefined()
    {
        // Arrange
        var sut = new KustoDatabaseScriptCommand(Script, (KustoScriptErrorMode)42);

        // Act
        var act = sut.GetQueryText;

        // Assert
        act.Should().Throw<InvalidOperationException>().WithMessage("ErrorMode*");
    }

    [Fact]
    public void ReadResult_Maps_The_Rows()
    {
        // Arrange
        var operationId = Guid.NewGuid();

        using var table = new DataTable();
        table.Columns.Add("OperationId", typeof(Guid));
        table.Columns.Add("CommandType", typeof(string));
        table.Columns.Add("CommandText", typeof(string));
        table.Columns.Add("Result", typeof(string));
        table.Columns.Add("Reason", typeof(string));
        table.Rows.Add(operationId, "TableCreate", Script, "Completed", string.Empty);

        using var reader = table.CreateDataReader();

        // Act
        var actual = new KustoDatabaseScriptCommand(Script).ReadResult(reader, KustoJsonSerializerOptions.Default);

        // Assert
        actual.Should().Equal(
            new KustoDatabaseScriptCommandResult(
                operationId,
                "TableCreate",
                Script,
                "Completed",
                string.Empty));
    }
}