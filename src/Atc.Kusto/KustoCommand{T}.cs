namespace Atc.Kusto;

/// <summary>
/// Represents an abstract base class for Kusto commands that return rows, such as <c>.show tables</c>.
/// Inherits from <see cref="KustoScript"/> and implements <see cref="IKustoCommand{T}"/>.
/// </summary>
/// <typeparam name="T">The type of the rows returned by the command.</typeparam>
public abstract record KustoCommand<T> : KustoScript, IKustoCommand<T[]>
{
    /// <inheritdoc />
    public virtual T[]? ReadResult(
        IDataReader reader,
        JsonSerializerOptions serializerOptions)
        => reader.ReadObjects<T>(serializerOptions);
}