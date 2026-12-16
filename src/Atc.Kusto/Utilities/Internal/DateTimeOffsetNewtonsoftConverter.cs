namespace Atc.Kusto.Utilities.Internal;

/// <summary>
/// Writes a <see cref="DateTimeOffset"/> as a <see cref="DateTime"/> in UTC.
/// </summary>
/// <remarks>
/// The Kusto SDK can't convert a <see cref="DateTimeOffset"/> inside a <c>dynamic</c> value and throws.
/// </remarks>
internal sealed class DateTimeOffsetNewtonsoftConverter : Newtonsoft.Json.JsonConverter
{
    /// <inheritdoc />
    public override bool CanRead => false;

    /// <inheritdoc />
    public override bool CanConvert(Type objectType)
        => objectType == typeof(DateTimeOffset) ||
           objectType == typeof(DateTimeOffset?);

    /// <inheritdoc />
    public override void WriteJson(
        Newtonsoft.Json.JsonWriter writer,
        object? value,
        Newtonsoft.Json.JsonSerializer serializer)
        => writer.WriteValue(((DateTimeOffset?)value)?.UtcDateTime);

    /// <inheritdoc />
    public override object ReadJson(
        Newtonsoft.Json.JsonReader reader,
        Type objectType,
        object? existingValue,
        Newtonsoft.Json.JsonSerializer serializer)
        => throw new NotSupportedException();
}