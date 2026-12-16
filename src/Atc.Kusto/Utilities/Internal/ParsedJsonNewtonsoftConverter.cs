namespace Atc.Kusto.Utilities.Internal;

/// <summary>
/// Writes the JSON of a <see cref="JsonElement"/>, <see cref="JsonDocument"/> or <see cref="JsonNode"/>.
/// </summary>
/// <remarks>
/// The Kusto SDK takes a <c>dynamic</c> value as a <see cref="JToken"/>, so it is serialized with Newtonsoft.Json,
/// which does not know the types of System.Text.Json and would write their properties, such as <c>ValueKind</c>.
/// </remarks>
internal sealed class ParsedJsonNewtonsoftConverter : Newtonsoft.Json.JsonConverter
{
    /// <inheritdoc />
    public override bool CanRead => false;

    /// <inheritdoc />
    public override bool CanConvert(Type objectType)
        => objectType == typeof(JsonElement) ||
           objectType == typeof(JsonElement?) ||
           objectType == typeof(JsonDocument) ||
           typeof(JsonNode).IsAssignableFrom(objectType);

    /// <inheritdoc />
    public override void WriteJson(
        Newtonsoft.Json.JsonWriter writer,
        object? value,
        Newtonsoft.Json.JsonSerializer serializer)
    {
        using var textReader = new StringReader(JsonSerializer.Serialize(value));
        using var jsonReader = new Newtonsoft.Json.JsonTextReader(textReader);

        // Keep a string that looks like a date as a string.
        jsonReader.DateParseHandling = Newtonsoft.Json.DateParseHandling.None;

        JToken.ReadFrom(jsonReader).WriteTo(writer);
    }

    /// <inheritdoc />
    public override object ReadJson(
        Newtonsoft.Json.JsonReader reader,
        Type objectType,
        object? existingValue,
        Newtonsoft.Json.JsonSerializer serializer)
        => throw new NotSupportedException();
}