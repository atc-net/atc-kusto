namespace Atc.Kusto;

/// <summary>
/// Defines an interface for Kusto commands that return results of a specified type, such as <c>.show tables</c>.
/// Extends the <see cref="IKustoScript"/> interface to include a method for reading the result.
/// </summary>
/// <typeparam name="T">The type of the result returned by the command.</typeparam>
public interface IKustoCommand<out T> : IKustoScript
{
    /// <summary>
    /// Reads and converts the result of a Kusto command from an <see cref="IDataReader"/>
    /// into an instance of type <typeparamref name="T"/>.
    /// </summary>
    /// <param name="reader">The <see cref="IDataReader"/> instance used to read the rows the command returned.</param>
    /// <param name="serializerOptions">
    /// The JSON serializer settings of the connection (<see cref="Options.AtcKustoOptions.SerializerOptions"/>).
    /// Pass them on, e.g. <c>reader.ReadObjects&lt;TableInfo&gt;(serializerOptions)</c>.
    /// </param>
    /// <returns>An instance of <typeparamref name="T"/> representing the result, or null if no result is available.</returns>
    T? ReadResult(
        IDataReader reader,
        JsonSerializerOptions serializerOptions);
}