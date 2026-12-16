namespace Atc.Kusto.Analyzer.Helpers;

/// <summary>
/// Provides shared helper methods for Kusto analyzers.
/// </summary>
internal static class KustoAnalyzerHelper
{
    /// <summary>
    /// Determines whether the specified symbol should be analyzed by checking if it's a concrete class/struct
    /// that inherits from KustoScript.
    /// </summary>
    /// <param name="namedTypeSymbol">The named type symbol to check.</param>
    public static bool ShouldAnalyzeSymbol(INamedTypeSymbol namedTypeSymbol)
    {
        // Skip if this is an abstract class, interface, or not a class/record
        if (namedTypeSymbol.IsAbstract || (namedTypeSymbol.TypeKind != TypeKind.Class && namedTypeSymbol.TypeKind != TypeKind.Struct))
        {
            return false;
        }

        return InheritsFromKustoScript(namedTypeSymbol);
    }

    /// <summary>
    /// Gets the first syntax reference for the specified symbol, or null if none exists.
    /// </summary>
    /// <param name="namedTypeSymbol">The named type symbol to get the syntax reference from.</param>
    public static SyntaxReference? GetSyntaxReference(
        INamedTypeSymbol namedTypeSymbol)
    {
        var syntaxReferences = namedTypeSymbol.DeclaringSyntaxReferences;
        return syntaxReferences.Length > 0 ? syntaxReferences[0] : null;
    }

    /// <summary>
    /// Gets the identifier token for a class or record declaration.
    /// </summary>
    /// <param name="syntaxReference">The syntax reference to extract the identifier from.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    public static SyntaxToken? GetTypeIdentifier(
        SyntaxReference syntaxReference,
        CancellationToken cancellationToken)
    {
        var declaration = syntaxReference.GetSyntax(cancellationToken);

        return declaration switch
        {
            ClassDeclarationSyntax classDecl => classDecl.Identifier,
            RecordDeclarationSyntax recordDecl => recordDecl.Identifier,
            _ => null,
        };
    }

    /// <summary>
    /// Gets the location of the type identifier for diagnostic reporting.
    /// </summary>
    /// <param name="syntaxReference">The syntax reference to extract the location from.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    public static Location? GetDiagnosticLocation(
        SyntaxReference syntaxReference,
        CancellationToken cancellationToken)
        => GetTypeIdentifier(syntaxReference, cancellationToken)?.GetLocation();

    /// <summary>
    /// Finds the corresponding .kusto file for a given class file path.
    /// </summary>
    /// <param name="additionalFiles">The collection of additional files provided to the analyzer.</param>
    /// <param name="classFilePath">The file path of the C# class to find a matching .kusto file for.</param>
    public static AdditionalText? FindKustoFile(
        ImmutableArray<AdditionalText> additionalFiles,
        string classFilePath)
    {
        var classFileName = classFilePath.GetFileNameWithoutExtension();
        var classDirectory = classFilePath.GetDirectoryName();
        var expectedKustoFileName = $"{classFileName}.kusto";

        // Find the corresponding .kusto file in AdditionalFiles
        // Match by both filename and directory to handle multiple files with the same name
        return additionalFiles.FirstOrDefault(file =>
        {
            if (string.IsNullOrEmpty(file.Path))
            {
                return false;
            }

            var fileName = file.Path.GetFileName();
            if (!fileName.Equals(expectedKustoFileName, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            var fileDirectory = file.Path.GetDirectoryName();
            return fileDirectory.Equals(classDirectory, StringComparison.OrdinalIgnoreCase);
        });
    }

    /// <summary>
    /// Checks whether a .kusto file exists for the given class file path.
    /// </summary>
    /// <param name="additionalFiles">The collection of additional files provided to the analyzer.</param>
    /// <param name="classFilePath">The file path of the C# class to check for a matching .kusto file.</param>
    public static bool KustoFileExists(
        ImmutableArray<AdditionalText> additionalFiles,
        string classFilePath)
        => FindKustoFile(additionalFiles, classFilePath) is not null;

    /// <summary>
    /// Determines whether the specified type symbol inherits from KustoScript.
    /// </summary>
    /// <param name="typeSymbol">The type symbol to check for KustoScript inheritance.</param>
    public static bool InheritsFromKustoScript(INamedTypeSymbol typeSymbol)
    {
        var baseType = typeSymbol.BaseType;

        while (baseType != null)
        {
            if (baseType.Name == Constants.KustoScriptBaseClassName)
            {
                return true;
            }

            baseType = baseType.BaseType;
        }

        return false;
    }

    /// <summary>
    /// Gets the result type T from a type that inherits from KustoQuery&lt;T&gt;, KustoStreamingQuery&lt;T&gt; or KustoCommand&lt;T&gt;.
    /// </summary>
    /// <param name="typeSymbol">The type symbol to extract the result type from.</param>
    /// <returns>The result type T if found; otherwise null.</returns>
    public static INamedTypeSymbol? GetResultType(INamedTypeSymbol typeSymbol)
    {
        var baseType = typeSymbol.BaseType;

        while (baseType != null)
        {
            if (HasKustoResultType(baseType) &&
                baseType.TypeArguments.Length > 0 &&
                baseType.TypeArguments[0] is INamedTypeSymbol resultType)
            {
                return resultType;
            }

            baseType = baseType.BaseType;
        }

        return null;
    }

    /// <summary>
    /// Determines whether the specified type is KustoQuery&lt;T&gt;, KustoStreamingQuery&lt;T&gt; or KustoCommand&lt;T&gt;.
    /// </summary>
    private static bool HasKustoResultType(INamedTypeSymbol typeSymbol)
        => typeSymbol is
        {
            IsGenericType: true,
            Name: Constants.KustoQueryBaseClassName or
                  Constants.KustoStreamingQueryBaseClassName or
                  Constants.KustoCommandBaseClassName,
        };

    /// <summary>
    /// Determines whether the specified type inherits from KustoCommand&lt;T&gt;, a command that returns rows.
    /// </summary>
    /// <param name="typeSymbol">The type symbol to check.</param>
    public static bool IsCommandWithResult(INamedTypeSymbol typeSymbol)
    {
        var baseType = typeSymbol.BaseType;

        while (baseType != null)
        {
            if (baseType is { IsGenericType: true, Name: Constants.KustoCommandBaseClassName })
            {
                return true;
            }

            baseType = baseType.BaseType;
        }

        return false;
    }

    /// <summary>
    /// Determines whether the text of the specified type comes from code and not from a .kusto file: the type,
    /// or a base class below KustoScript, overrides GetQueryText() without calling the one that reads the file.
    /// </summary>
    /// <param name="typeSymbol">The type symbol to check.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    public static bool BuildsQueryTextInCode(
        INamedTypeSymbol typeSymbol,
        CancellationToken cancellationToken)
    {
        var currentType = typeSymbol;

        while (currentType != null && currentType.Name != Constants.KustoScriptBaseClassName)
        {
            var getQueryText = currentType
                .GetMembers(Constants.GetQueryTextMethodName)
                .OfType<IMethodSymbol>()
                .FirstOrDefault(method => method.IsOverride && method.Parameters.IsEmpty);

            // An override that calls base.GetQueryText() depends on the next override, or on the file
            if (getQueryText != null && !CallsBaseGetQueryText(getQueryText, cancellationToken))
            {
                return true;
            }

            currentType = currentType.BaseType;
        }

        return false;
    }

    private static bool CallsBaseGetQueryText(
        IMethodSymbol method,
        CancellationToken cancellationToken)
        => method.DeclaringSyntaxReferences
            .SelectMany(reference => reference.GetSyntax(cancellationToken).DescendantNodes())
            .OfType<MemberAccessExpressionSyntax>()
            .Any(access => access.Expression is BaseExpressionSyntax &&
                           access.Name.Identifier.ValueText == Constants.GetQueryTextMethodName);

    /// <summary>
    /// Checks if the type inherits from a generic type with a result (KustoQuery&lt;T&gt;, KustoStreamingQuery&lt;T&gt; or KustoCommand&lt;T&gt;).
    /// </summary>
    /// <param name="typeSymbol">The type symbol to check.</param>
    /// <returns>True if the type has a result type; otherwise false.</returns>
    public static bool HasResultType(INamedTypeSymbol typeSymbol)
        => GetResultType(typeSymbol) is not null;

    /// <summary>
    /// Gets the public properties of a type symbol.
    /// </summary>
    /// <param name="typeSymbol">The type symbol to get properties from.</param>
    /// <returns>A list of public property names.</returns>
    public static IReadOnlyList<string> GetPublicPropertyNames(
        INamedTypeSymbol typeSymbol)
    {
        var properties = new List<string>();

        // Get properties from the type and its base types (except object)
        var currentType = typeSymbol;
        while (currentType != null && currentType.SpecialType != SpecialType.System_Object)
        {
            foreach (var member in currentType.GetMembers())
            {
                if (member is IPropertySymbol property &&
                    property.DeclaredAccessibility == Accessibility.Public &&
                    !property.IsStatic &&
                    !property.IsIndexer &&
                    !properties.Contains(property.Name, StringComparer.Ordinal))
                {
                    properties.Add(property.Name);
                }
            }

            currentType = currentType.BaseType;
        }

        return properties;
    }
}