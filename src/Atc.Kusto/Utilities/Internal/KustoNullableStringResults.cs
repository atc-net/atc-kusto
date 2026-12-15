namespace Atc.Kusto.Utilities.Internal;

/// <summary>
/// Maps empty Kusto <c>string</c> values to <see langword="null"/> for nullable <see cref="string"/> properties,
/// when a connection turns on <see cref="AtcKustoOptions.ConvertEmptyNullableStringsToNull"/>.
/// </summary>
/// <remarks>
/// Kusto's <c>string</c> type has no null, so a missing value arrives as <c>""</c>.
/// The setting is stored as a marker in <see cref="JsonSerializerOptions.Converters"/>: the row mapping only
/// receives the serializer settings, and the converter list survives <c>new JsonSerializerOptions(other)</c>,
/// which the registration uses to copy caller-supplied options.
/// </remarks>
internal static class KustoNullableStringResults
{
    private static readonly ConditionalWeakTable<JsonSerializerOptions, ConcurrentDictionary<Type, HashSet<string>>> PropertyNamesCache = new();

    public static bool IsEnabled(JsonSerializerOptions options)
        => options.Converters.Any(c => c is ConvertEmptyNullableStringsToNullMarker);

    /// <summary>
    /// Turns the mapping on or off for <paramref name="options"/>.
    /// System.Text.Json throws <see cref="InvalidOperationException"/> once the settings have been used.
    /// </summary>
    /// <param name="options">The serializer settings of the connection.</param>
    /// <param name="enabled">Whether empty strings map to <see langword="null"/>.</param>
    public static void Configure(
        JsonSerializerOptions options,
        bool enabled)
    {
        var marker = options.Converters.FirstOrDefault(c => c is ConvertEmptyNullableStringsToNullMarker);

        switch (enabled)
        {
            case true when marker is null:
                options.Converters.Add(new ConvertEmptyNullableStringsToNullMarker());
                break;
            case false when marker is not null:
                options.Converters.Remove(marker);
                break;
        }
    }

    /// <summary>
    /// Gets the JSON names of the nullable <see cref="string"/> properties of <typeparamref name="T"/>,
    /// or <see langword="null"/> when the mapping is off.
    /// </summary>
    /// <typeparam name="T">The type the rows map to.</typeparam>
    /// <param name="options">The serializer settings of the connection.</param>
    /// <returns>The JSON property names, cached per settings instance and type.</returns>
    public static HashSet<string>? GetPropertyNames<T>(
        JsonSerializerOptions options)
    {
        if (!IsEnabled(options))
        {
            return null;
        }

        return PropertyNamesCache
            .GetValue(options, _ => new ConcurrentDictionary<Type, HashSet<string>>())
            .GetOrAdd(typeof(T), FindPropertyNames, options);
    }

    private static HashSet<string> FindPropertyNames(
        Type type,
        JsonSerializerOptions options)
    {
        // Deserializing locks the settings anyway; GetTypeInfo needs them locked with a resolver.
        options.MakeReadOnly(populateMissingResolver: true);

        var comparer = options.PropertyNameCaseInsensitive
            ? StringComparer.OrdinalIgnoreCase
            : StringComparer.Ordinal;

        var typeInfo = options.GetTypeInfo(type);
        if (typeInfo.Kind != JsonTypeInfoKind.Object)
        {
            return new HashSet<string>(comparer);
        }

        var nullabilityContext = new NullabilityInfoContext();

        // IsSetNullable follows the constructor parameter for records, and the setter otherwise.
        return typeInfo.Properties
            .Where(p => p.PropertyType == typeof(string) &&
                        p.IsSetNullable &&
                        HasNullableAnnotations(p, nullabilityContext))
            .Select(p => p.Name)
            .ToHashSet(comparer);
    }

    /// <summary>
    /// Determines whether the code that declares the property uses nullable reference types.
    /// Without them, System.Text.Json reports every <see cref="string"/> as nullable.
    /// </summary>
    private static bool HasNullableAnnotations(
        JsonPropertyInfo property,
        NullabilityInfoContext nullabilityContext)
        => property.AttributeProvider is PropertyInfo propertyInfo &&
           nullabilityContext.Create(propertyInfo).ReadState != NullabilityState.Unknown;

    /// <summary>
    /// Marks the settings as opted in. It is never used as a converter: <see cref="CanConvert"/> is always
    /// <see langword="false"/>, and the conversion itself happens when <c>DataReaderExtensions</c> writes a row.
    /// </summary>
    /// <remarks>
    /// A real converter can't do this: it sees neither the Kusto column type (an empty <c>dynamic</c> value must
    /// stay <c>""</c>) nor whether the property is a nullable <see cref="string"/>.
    /// </remarks>
    private sealed class ConvertEmptyNullableStringsToNullMarker : JsonConverterFactory
    {
        public override bool CanConvert(Type typeToConvert)
            => false;

        public override JsonConverter CreateConverter(
            Type typeToConvert,
            JsonSerializerOptions options)
            => throw new NotSupportedException();
    }
}