namespace Atc.Kusto.Sample.Commands;

/// <summary>
/// A command that builds its text in code, because a table name can't be a query parameter.
/// It needs no .kusto file. Never build the text from user input.
/// </summary>
public sealed record DropTableCommand(string TableName)
    : KustoCommand
{
    public override string GetQueryText()
        => $".drop table ['{TableName}'] ifexists";
}