using System;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace LogFly.Generator
{
    internal sealed record LogAreaClass
    {
        private const int InfoLevel = 1;
        private const string ClassNameSuffix = "Log";
        private const string ReleaseSymbolPrefix = "LOG_AREA_";

        private static readonly SymbolDisplayFormat s_escapedFullName = SymbolDisplayFormat.FullyQualifiedFormat
            .WithGlobalNamespaceStyle(SymbolDisplayGlobalNamespaceStyle.Omitted);

        private LogAreaClass(Diagnostic diagnostic)
        {
            Diagnostic = diagnostic;
        }

        private LogAreaClass(INamedTypeSymbol symbol, string areaName, string releaseSymbol, int defaultLevel)
        {
            EscapedClassName = symbol.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);
            EscapedNamespace = symbol.ContainingNamespace.IsGlobalNamespace ? null : symbol.ContainingNamespace.ToDisplayString(s_escapedFullName);
            GeneratedFileName = FileNameFor(symbol.ToDisplayString());
            AreaName = areaName;
            ReleaseSymbol = releaseSymbol;
            DefaultLevel = defaultLevel;
        }

        public Diagnostic Diagnostic { get; }
        public string EscapedClassName { get; }
        public string EscapedNamespace { get; }
        public string GeneratedFileName { get; }
        public string AreaName { get; }
        public string ReleaseSymbol { get; }
        public int DefaultLevel { get; }

        public static LogAreaClass Read(GeneratorAttributeSyntaxContext attributedClass)
        {
            INamedTypeSymbol symbol = (INamedTypeSymbol)attributedClass.TargetSymbol;
            TypeDeclarationSyntax declaration = (TypeDeclarationSyntax)attributedClass.TargetNode;
            AttributeData attribute = FirstLogAreaAttribute(symbol, attributedClass.Attributes[0].AttributeClass);
            if (symbol.TypeKind != TypeKind.Class || !IsWrittenOn(declaration, attribute))
            {
                return null;
            }

            Location className = declaration.Identifier.GetLocation();
            bool isPartial = declaration.Modifiers.Any(SyntaxKind.PartialKeyword);
            if (!symbol.IsStatic || !isPartial || symbol.ContainingType != null || symbol.IsGenericType)
            {
                return new LogAreaClass(Diagnostic.Create(Descriptors.UnsupportedClass, className, symbol.Name));
            }

            string areaName = attribute.ConstructorArguments.Select(argument => argument.Value as string).FirstOrDefault()
                ?? AreaNameFromClassName(symbol.Name);
            string upperCaseName = areaName.ToUpperInvariant();
            if (!upperCaseName.Any(IsSymbolCharacter))
            {
                return new LogAreaClass(Diagnostic.Create(Descriptors.UnusableAreaName, className, areaName));
            }

            string releaseSymbol = ReleaseSymbolPrefix + string.Concat(upperCaseName.Select(character => IsSymbolCharacter(character) ? character : '_'));
            int defaultLevel = attribute.NamedArguments
                .Where(argument => argument.Key == "DefaultLevel")
                .Select(argument => argument.Value.Value as int?)
                .FirstOrDefault() ?? InfoLevel;
            return new LogAreaClass(symbol, areaName, releaseSymbol, defaultLevel);
        }

        private static AttributeData FirstLogAreaAttribute(INamedTypeSymbol symbol, INamedTypeSymbol attributeClass)
        {
            return symbol.GetAttributes()
                .First(attribute => SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, attributeClass));
        }

        private static bool IsWrittenOn(TypeDeclarationSyntax declaration, AttributeData attribute)
        {
            SyntaxReference written = attribute.ApplicationSyntaxReference;
            return written.SyntaxTree == declaration.SyntaxTree && declaration.Span.Contains(written.Span);
        }

        private static string AreaNameFromClassName(string className)
        {
            return className.Length > ClassNameSuffix.Length && className.EndsWith(ClassNameSuffix, StringComparison.Ordinal)
                ? className.Substring(0, className.Length - ClassNameSuffix.Length)
                : className;
        }

        private static bool IsSymbolCharacter(char character)
        {
            return character is >= 'A' and <= 'Z' or >= '0' and <= '9';
        }

        private static string FileNameFor(string fullClassName)
        {
            const uint FnvOffsetBasis = 2166136261;
            const uint FnvPrime = 16777619;

            uint hash = FnvOffsetBasis;
            StringBuilder fileName = new StringBuilder(fullClassName.Length);
            foreach (char character in fullClassName)
            {
                hash = unchecked((hash ^ character) * FnvPrime);
                fileName.Append(char.IsLetterOrDigit(character) || character == '.' ? character : '_');
            }

            return $"{fileName}.{hash:x8}.g.cs";
        }
    }
}
