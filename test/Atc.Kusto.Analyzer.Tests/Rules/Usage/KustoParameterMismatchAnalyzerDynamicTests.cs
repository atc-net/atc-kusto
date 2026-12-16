namespace Atc.Kusto.Analyzer.Tests.Rules.Usage;

public sealed partial class KustoParameterMismatchAnalyzerTests
{
    private const string DynamicKustoFileContent = """
                                                   declare query_parameters (
                                                       deviceIds:dynamic
                                                   );
                                                   Devices | where DeviceId in (deviceIds)
                                                   """;

    [Theory]
    [InlineData("IReadOnlyList<string>")]
    [InlineData("IReadOnlyList<string>?")]
    [InlineData("List<int>")]
    [InlineData("IEnumerable<Guid>")]
    [InlineData("string[]")]
    [InlineData("long[]?")]
    [InlineData("Dictionary<string, string>")]
    [InlineData("DeviceFilter")]
    [InlineData("DeviceFilter?")]
    [InlineData("object")]
    public async Task NoDiagnostic_Dynamic_ForTypesSentAsDynamic(
        string csharpType)
    {
        // Arrange
        var code = $$"""
                     #nullable enable
                     namespace Atc.Kusto;
                     using System;
                     using System.Collections.Generic;

                     public abstract record KustoScript;

                     public record DeviceFilter(string Name, int Limit);

                     public record MyQuery({{csharpType}} DeviceIds) : KustoScript;
                     """;

        var test = new CSharpAnalyzerTest<KustoParameterMismatchAnalyzer, DefaultVerifier>
        {
            ReferenceAssemblies = ReferenceAssemblies.Net.Net100,
            TestCode = code,
        };

        test.TestState.AdditionalFiles.Add(("/0/Test0.kusto", DynamicKustoFileContent));

        // Act & Assert
        await test.RunAsync(TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task NoDiagnostic_Dynamic_WithDefaultValues()
    {
        // Arrange
        const string code = """
                            namespace Atc.Kusto;
                            using System;
                            using System.Collections.Generic;

                            public abstract record KustoScript;

                            public record MyQuery(DateTime FromUtc, IReadOnlyList<string>? DeviceIds, string[]? Tags, long Limit) : KustoScript;
                            """;

        const string kustoFileContent = """
                                        declare query_parameters (
                                            fromUtc:datetime,
                                            deviceIds:dynamic = dynamic([]),
                                            tags:dynamic = dynamic(["a", "b"]),
                                            limit:long = 100
                                        );
                                        Devices | take limit
                                        """;

        var test = new CSharpAnalyzerTest<KustoParameterMismatchAnalyzer, DefaultVerifier>
        {
            ReferenceAssemblies = ReferenceAssemblies.Net.Net100,
            TestCode = code,
        };

        test.TestState.AdditionalFiles.Add(("/0/Test0.kusto", kustoFileContent));

        // Act & Assert
        await test.RunAsync(TestContext.Current.CancellationToken);
    }

    [Theory]
    [InlineData("DateTime", "datetime")]
    [InlineData("DateTimeOffset", "datetime")]
    [InlineData("DateTimeOffset?", "datetime")]
    [InlineData("Guid", "guid")]
    [InlineData("TimeSpan", "timespan")]
    [InlineData("DeviceKind", "string")]
    [InlineData("DeviceKind?", "string")]
    public async Task NoDiagnostic_ATCK303_ForTypesSentAsMatchingScalars(
        string csharpType,
        string kustoType)
    {
        // Arrange
        var code = $$"""
                     #nullable enable
                     namespace Atc.Kusto;
                     using System;

                     public abstract record KustoScript;

                     public enum DeviceKind { Meter, Sensor }

                     public record MyQuery({{csharpType}} Value) : KustoScript;
                     """;

        var kustoFileContent = $"""
                                declare query_parameters (
                                    value:{kustoType}
                                );
                                Devices
                                """;

        var test = new CSharpAnalyzerTest<KustoParameterMismatchAnalyzer, DefaultVerifier>
        {
            ReferenceAssemblies = ReferenceAssemblies.Net.Net100,
            TestCode = code,
        };

        test.TestState.AdditionalFiles.Add(("/0/Test0.kusto", kustoFileContent));

        // Act & Assert
        await test.RunAsync(TestContext.Current.CancellationToken);
    }

    [Theory]
    [InlineData("string", "string")]
    [InlineData("long", "long")]
    [InlineData("int?", "int")]
    [InlineData("bool", "bool")]
    [InlineData("double", "double")]
    [InlineData("decimal", "decimal")]
    [InlineData("DateTime", "DateTime")]
    [InlineData("DateTimeOffset", "DateTimeOffset")]
    [InlineData("TimeSpan", "TimeSpan")]
    [InlineData("Guid", "Guid")]
    [InlineData("DeviceKind", "DeviceKind")]
    [InlineData("DeviceKind?", "DeviceKind")]
    public async Task ReportsDiagnostic_ATCK303_Dynamic_ForTypesSentAsScalars(
        string csharpType,
        string expectedTypeName)
    {
        // Arrange
        var code = $$"""
                     #nullable enable
                     namespace Atc.Kusto;
                     using System;

                     public abstract record KustoScript;

                     public enum DeviceKind { Meter, Sensor }

                     public record {|#0:MyQuery|}({{csharpType}} DeviceIds) : KustoScript;
                     """;

        var expected = new DiagnosticResult(RuleIdentifierConstants.Usage.ParameterTypeMismatch, DiagnosticSeverity.Error)
            .WithLocation(0)
            .WithArguments("DeviceIds", expectedTypeName, "dynamic");

        var test = new CSharpAnalyzerTest<KustoParameterMismatchAnalyzer, DefaultVerifier>
        {
            ReferenceAssemblies = ReferenceAssemblies.Net.Net100,
            TestCode = code,
            ExpectedDiagnostics = { expected },
        };

        test.TestState.AdditionalFiles.Add(("/0/Test0.kusto", DynamicKustoFileContent));

        // Act & Assert
        await test.RunAsync(TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task ReportsDiagnostic_ATCK303_ListAgainstScalar_ShowsTheGenericTypeName()
    {
        // Arrange
        const string code = """
                            namespace Atc.Kusto;
                            using System.Collections.Generic;

                            public abstract record KustoScript;

                            public record {|#0:MyQuery|}(IReadOnlyList<string> DeviceIds) : KustoScript;
                            """;

        const string kustoFileContent = """
                                        declare query_parameters (
                                            deviceIds:string
                                        );
                                        Devices | take 10
                                        """;

        var expected = new DiagnosticResult(RuleIdentifierConstants.Usage.ParameterTypeMismatch, DiagnosticSeverity.Error)
            .WithLocation(0)
            .WithArguments("DeviceIds", "IReadOnlyList<string>", "string");

        var test = new CSharpAnalyzerTest<KustoParameterMismatchAnalyzer, DefaultVerifier>
        {
            ReferenceAssemblies = ReferenceAssemblies.Net.Net100,
            TestCode = code,
            ExpectedDiagnostics = { expected },
        };

        test.TestState.AdditionalFiles.Add(("/0/Test0.kusto", kustoFileContent));

        // Act & Assert
        await test.RunAsync(TestContext.Current.CancellationToken);
    }
}