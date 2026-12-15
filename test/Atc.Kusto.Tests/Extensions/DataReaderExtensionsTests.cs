namespace Atc.Kusto.Tests.Extensions;

public sealed class DataReaderExtensionsTests
{
    public record TestObject(
        string Property1,
        string Property2,
        string Property3);

    public record BooleanTestObject(
        bool IsActive,
        bool IsEnabled);

    public record NullableBooleanTestObject(bool? IsConnected);

    public record DateOnlyTestObject(
        string Name,
        DateOnly EventDate);

    public record NullableStringTestObject(
        [property: System.Text.Json.Serialization.JsonPropertyName("wire_reason")] string? Optional,
        string Required,
        NullableStringNestedObject Nested);

    public record NullableStringNestedObject(string? Value);

#nullable disable
    public record UnannotatedStringTestObject(string Name)
    {
        public string Description { get; set; }
    }
#nullable restore

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ReadObjects_Maps_Only_Empty_Nullable_String_Columns_To_Null_When_Enabled(
        bool enabled)
    {
        // Arrange - Kusto has no null string, so a missing value arrives as "".
        // The nested dynamic value and the non-nullable string must keep their "".
        var options = new AtcKustoOptions { ConvertEmptyNullableStringsToNull = enabled };

        using var table = new DataTable();
        table.Columns.Add("wire_reason", typeof(string));
        table.Columns.Add("Required", typeof(string));
        table.Columns.Add("Nested", typeof(object));

        foreach (var value in new object[] { string.Empty, " ", "reason", DBNull.Value })
        {
            table.Rows.Add(value, string.Empty, Newtonsoft.Json.Linq.JToken.Parse("""{"value":""}"""));
        }

        using var reader = table.CreateDataReader();

        // Act
        var actual = reader.ReadObjects<NullableStringTestObject>(options.SerializerOptions);

        // Assert
        actual.Select(r => r.Optional).Should().Equal(enabled
            ? new string?[] { null, " ", "reason", null }
            : new string?[] { string.Empty, " ", "reason", null });
        actual.Should().OnlyContain(r => r.Required.Length == 0 && r.Nested.Value == string.Empty);
    }

    [Fact]
    public void ReadObject_Maps_An_Empty_Nullable_String_Column_To_Null_When_Enabled()
    {
        // Arrange - streaming queries map each row with ReadObject, so it must behave like ReadObjects
        var options = new AtcKustoOptions { ConvertEmptyNullableStringsToNull = true };

        using var table = new DataTable();
        table.Columns.Add("wire_reason", typeof(string));
        table.Columns.Add("Required", typeof(string));
        table.Columns.Add("Nested", typeof(object));
        table.Rows.Add(string.Empty, string.Empty, Newtonsoft.Json.Linq.JToken.Parse("""{"value":""}"""));

        using var reader = table.CreateDataReader();
        reader.Read();

        // Act
        var actual = reader.ReadObject<NullableStringTestObject>(options.SerializerOptions);

        // Assert
        actual.Optional.Should().BeNull();
        actual.Required.Should().BeEmpty();
    }

    [Fact]
    public void ReadObjects_Keeps_An_Empty_String_When_The_Type_Has_No_Nullable_Annotations()
    {
        // Arrange
        var options = new AtcKustoOptions { ConvertEmptyNullableStringsToNull = true };

        using var table = new DataTable();
        table.Locale = CultureInfo.InvariantCulture;
        table.Columns.Add("Name", typeof(string));
        table.Columns.Add("Description", typeof(string));
        table.Rows.Add(string.Empty, string.Empty);

        using var reader = table.CreateDataReader();

        // Act
        var actual = reader.ReadObjects<UnannotatedStringTestObject>(options.SerializerOptions);

        // Assert
        var row = actual.Should().ContainSingle().Subject;
        row.Name.Should().BeEmpty();
        row.Description.Should().BeEmpty();
    }

    [Fact]
    public void ReadObject_Keeps_An_Empty_String_From_A_Dynamic_Column()
    {
        // Arrange - a dynamic column can hold a real empty string, which differs from null
        var options = new AtcKustoOptions { ConvertEmptyNullableStringsToNull = true };

        using var table = new DataTable();
        table.Columns.Add("wire_reason", typeof(object));
        table.Columns.Add("Required", typeof(string));
        table.Columns.Add("Nested", typeof(object));
        table.Rows.Add(string.Empty, string.Empty, Newtonsoft.Json.Linq.JToken.Parse("""{"value":null}"""));

        using var reader = table.CreateDataReader();
        reader.Read();

        // Act
        var actual = reader.ReadObject<NullableStringTestObject>(options.SerializerOptions);

        // Assert
        actual.Optional.Should().BeEmpty();
        actual.Nested.Value.Should().BeNull();
    }

    [Fact]
    public void ConvertEmptyNullableStringsToNull_Does_Not_Change_Plain_Json_Deserialization()
    {
        // Arrange
        var options = new AtcKustoOptions { ConvertEmptyNullableStringsToNull = true };

        // Act
        var actual = JsonSerializer.Deserialize<NullableStringTestObject>(
            """{"wire_reason":"","required":"","nested":{"value":""}}""",
            options.SerializerOptions);

        // Assert
        actual!.Optional.Should().BeEmpty();
    }

    [Fact]
    public void ReadObject_Returns_The_Row_The_Reader_Is_On()
    {
        // Arrange - a reader with two rows, moved to the second row
        using var table = new DataTable();
        table.Columns.Add("Property1", typeof(string));
        table.Columns.Add("Property2", typeof(string));
        table.Columns.Add("Property3", typeof(string));
        table.Rows.Add("first-1", "first-2", "first-3");
        table.Rows.Add("second-1", "second-2", "second-3");

        using var reader = table.CreateDataReader();
        reader.Read(); // now on the first row
        reader.Read(); // now on the second row

        // Act
        var actual = reader.ReadObject<TestObject>(KustoJsonSerializerOptions.Default);

        // Assert
        actual.Should().Be(new TestObject("second-1", "second-2", "second-3"));
    }

    [Fact]
    public void ReadObject_Gives_The_Same_Result_As_ReadObjects()
    {
        // Arrange - one row where a bool arrives as the number 1, as Kusto's query reader sends it.
        // Both methods must convert it to true, because they share the same row conversion.
        using var table = new DataTable();
        table.Columns.Add("IsActive", typeof(sbyte));
        table.Columns.Add("IsEnabled", typeof(bool));
        table.Rows.Add((sbyte)1, false);

        using var readerForReadObjects = table.CreateDataReader();
        using var readerForReadObject = table.CreateDataReader();
        readerForReadObject.Read(); // ReadObject maps the row the reader is on, so move to it first

        var expected = new BooleanTestObject(IsActive: true, IsEnabled: false);

        // Act
        var fromReadObjects = readerForReadObjects.ReadObjects<BooleanTestObject>(KustoJsonSerializerOptions.Default);
        var fromReadObject = readerForReadObject.ReadObject<BooleanTestObject>(KustoJsonSerializerOptions.Default);

        // Assert
        fromReadObjects.Should().Equal(expected);
        fromReadObject.Should().Be(expected);
    }

    [Theory, AutoNSubstituteData]
    public void ReadObjects_Returns_An_Object_For_Each_Row(
        List<TestObject> data,
        IDataReader dataReader)
    {
        // Arrange
        var properties = typeof(TestObject).GetProperties();
        var fieldNames = properties.Select(p => p.Name).ToArray();
        var values = data.Select(d => properties.Select(p => p.GetValue(d)!).ToArray()).ToArray();
        var index = -1;

        dataReader.FieldCount
            .Returns(fieldNames.Length);

        dataReader
            .GetName(0)
            .ReturnsForAnyArgs(x => fieldNames[x.Arg<int>()]);

        dataReader
            .Read()
            .Returns(_ => ++index < data.Count);

        dataReader
            .GetValues(null!)
            .ReturnsForAnyArgs(x => x.Arg<object[]>().CopyFrom(values[index], 0));

        dataReader
            .GetValue(0)
            .ReturnsForAnyArgs(x => values[index][x.Arg<int>()]);

        // Act
        var actual = dataReader.ReadObjects<TestObject>(KustoJsonSerializerOptions.Default);

        // Assert
        actual.Should().BeEquivalentTo(data);
    }

    [Theory, AutoNSubstituteData]
    public void ReadObjectsFromNextResult_Moves_To_The_Next_Result_And_Returns_Its_Rows(
        List<TestObject> data,
        IDataReader dataReader)
    {
        // Arrange
        var properties = typeof(TestObject).GetProperties();
        var fieldNames = properties.Select(p => p.Name).ToArray();
        var values = data.Select(d => properties.Select(p => p.GetValue(d)!).ToArray()).ToArray();
        var index = -1;

        dataReader.FieldCount
            .Returns(fieldNames.Length);

        dataReader
            .GetName(0)
            .ReturnsForAnyArgs(x => fieldNames[x.Arg<int>()]);

        dataReader
            .Read()
            .Returns(_ => ++index < data.Count);

        dataReader
            .GetValues(null!)
            .ReturnsForAnyArgs(x => x.Arg<object[]>().CopyFrom(values[index], 0));

        dataReader
            .GetValue(0)
            .ReturnsForAnyArgs(x => values[index][x.Arg<int>()]);

        dataReader
            .NextResult()
            .Returns(true);

        // Act
        var actual = dataReader.ReadObjectsFromNextResult<TestObject>(KustoJsonSerializerOptions.Default);

        // Assert
        actual.Should().BeEquivalentTo(data);
        dataReader.Received(1).NextResult();
    }

    [Theory]
    [InlineData(1, 0, true, false)] // Kusto returns 1 for true, 0 for false
    [InlineData(42, 0, true, false)] // Any non-zero value should be true
    [InlineData(-1, 0, true, false)] // Negative non-zero should also be true
    public void ReadObjects_Should_Convert_Zero_To_False_And_Other_Numbers_To_True(
        int numericTrue,
        int numericFalse,
        bool expectedTrue,
        bool expectedFalse)
    {
        // Arrange - simulates Kusto returning numeric values for boolean columns (tobool() returns sbyte)
        var dataReader = Substitute.For<IDataReader>();

        var fieldNames = new[] { "IsActive", "IsEnabled" };
        object[] rowValues = [numericTrue, numericFalse];

        dataReader.FieldCount
            .Returns(2);

        dataReader
            .GetName(Arg.Any<int>())
            .Returns(x => fieldNames[x.Arg<int>()]);

        var readCount = 0;
        dataReader
            .Read()
            .Returns(_ => readCount++ < 1); // Return one row

        dataReader
            .GetValue(Arg.Any<int>())
            .Returns(x => rowValues[x.Arg<int>()]);

        // Act
        var actual = dataReader.ReadObjects<BooleanTestObject>(KustoJsonSerializerOptions.Default);

        // Assert
        Assert.Single(actual);
        Assert.Equal(expectedTrue, actual[0].IsActive);
        Assert.Equal(expectedFalse, actual[0].IsEnabled);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData((sbyte)0, false)]
    [InlineData((sbyte)1, true)]
    public void ReadObjects_Maps_A_Nullable_Boolean(
        sbyte? value,
        bool? expected)
    {
        // Arrange - Kusto's query reader sends a bool as an sbyte, and a null bool as DBNull
        using var table = CreateNullableBooleanTable(value);
        using var reader = table.CreateDataReader();

        // Act
        var actual = reader.ReadObjects<NullableBooleanTestObject>(KustoJsonSerializerOptions.Default);

        // Assert
        actual.Should().ContainSingle().Which.IsConnected.Should().Be(expected);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData((sbyte)0, false)]
    [InlineData((sbyte)1, true)]
    public void ReadObject_Maps_A_Nullable_Boolean(
        sbyte? value,
        bool? expected)
    {
        // Arrange - the same for a single row, as streaming queries read it
        using var table = CreateNullableBooleanTable(value);
        using var reader = table.CreateDataReader();
        reader.Read();

        // Act
        var actual = reader.ReadObject<NullableBooleanTestObject>(KustoJsonSerializerOptions.Default);

        // Assert
        actual.IsConnected.Should().Be(expected);
    }

    [Fact]
    public void ReadObjects_Should_Convert_DateTime_To_DateOnly()
    {
        // Arrange - simulates Kusto returning datetime values for date-only columns (e.g. startofday())
        var dataReader = Substitute.For<IDataReader>();

        var fieldNames = new[] { "Name", "EventDate" };
        var expectedDate = new DateTime(2024, 1, 15, 0, 0, 0, DateTimeKind.Utc);
        object[] rowValues = ["TestEvent", expectedDate];

        dataReader.FieldCount
            .Returns(2);

        dataReader
            .GetName(Arg.Any<int>())
            .Returns(x => fieldNames[x.Arg<int>()]);

        var readCount = 0;
        dataReader
            .Read()
            .Returns(_ => readCount++ < 1);

        dataReader
            .GetValue(Arg.Any<int>())
            .Returns(x => rowValues[x.Arg<int>()]);

        // Act
        var actual = dataReader.ReadObjects<DateOnlyTestObject>(KustoJsonSerializerOptions.Default);

        // Assert
        Assert.Single(actual);
        Assert.Equal("TestEvent", actual[0].Name);
        Assert.Equal(new DateOnly(2024, 1, 15), actual[0].EventDate);
    }

    [Fact]
    public void ReadObjects_Throws_When_No_SerializerOptions_Are_Given()
    {
        // Arrange
        using var table = new DataTable();
        using var reader = table.CreateDataReader();

        // Act
        var act = () => reader.ReadObjects<TestObject>(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("options");
    }

    private static DataTable CreateNullableBooleanTable(sbyte? value)
    {
        var table = new DataTable();
        table.Columns.Add("IsConnected", typeof(sbyte));
        table.Rows.Add(value is null ? DBNull.Value : value.Value);

        return table;
    }
}