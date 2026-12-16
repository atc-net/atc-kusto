namespace Atc.Kusto.Sample.Commands;

/// <summary>
/// A command that returns a single value instead of rows: it implements <see cref="IKustoCommand{T}"/> itself.
/// </summary>
public record CountTablesCommand
    : KustoScript, IKustoCommand<long>
{
    public long ReadResult(
        IDataReader reader,
        JsonSerializerOptions serializerOptions)
        => reader.Read()
            ? reader.GetInt64(0)
            : 0;
}