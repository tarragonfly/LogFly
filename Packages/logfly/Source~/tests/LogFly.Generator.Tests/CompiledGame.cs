using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Emit;

namespace LogFly.Generator.Tests
{
    internal sealed class CompiledGame
    {
        private const string UserFileName = "Game";

        private static readonly ImmutableArray<MetadataReference> s_platform = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES"))
            .Split(Path.PathSeparator)
            .Where(path => Path.GetDirectoryName(path) == Path.GetDirectoryName(typeof(object).Assembly.Location))
            .Select(path => (MetadataReference)MetadataReference.CreateFromFile(path))
            .ToImmutableArray();

        private static readonly byte[] s_unityEngine = CompileFolder("UnityEngine.CoreModule", "stubs");
        private static readonly byte[] s_logFly = CompileFolder("LogFly", "runtime", s_unityEngine);
        private static readonly byte[] s_unityScripting = CompileFolder("Unity.Scripting", Path.Combine("stubs", "6000.6"));

        private CompiledGame(Compilation compilation, GeneratorDriverRunResult generatorResult)
        {
            Compilation = compilation;
            GeneratorResult = generatorResult.Results.Single();
        }

        public static MetadataReference UnityScripting { get; } = MetadataReference.CreateFromImage(s_unityScripting);

        public Compilation Compilation { get; }

        public GeneratorRunResult GeneratorResult { get; }

        public IEnumerable<Diagnostic> WarningsAndErrors => Compilation.GetDiagnostics()
            .Where(diagnostic => diagnostic.Severity >= DiagnosticSeverity.Warning && !IsMissingDocumentationInUserCode(diagnostic));

        public static CompiledGame Compile(string[] symbols, params string[] sources)
        {
            return Compile(symbols, Array.Empty<MetadataReference>(), sources);
        }

        public static CompiledGame Compile(string[] symbols, MetadataReference[] extraReferences, params string[] sources)
        {
            GeneratorDriver driver = CSharpGeneratorDriver.Create(new LogAreaGenerator());
            return CompileWith(ref driver, symbols, extraReferences, sources);
        }

        public static CompiledGame CompileWith(ref GeneratorDriver driver, string[] symbols, MetadataReference[] extraReferences, params string[] sources)
        {
            CSharpParseOptions parseOptions = new CSharpParseOptions(LanguageVersion.CSharp9, DocumentationMode.Diagnose, preprocessorSymbols: symbols);
            ImmutableArray<MetadataReference> references = s_platform
                .Add(MetadataReference.CreateFromImage(s_unityEngine))
                .Add(MetadataReference.CreateFromImage(s_logFly));
            CSharpCompilation userCode = CSharpCompilation.Create(
                "Game",
                sources.Select((source, index) => CSharpSyntaxTree.ParseText(source, parseOptions, $"{UserFileName}{index}.cs")),
                references.AddRange(extraReferences),
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, warningLevel: 9999, nullableContextOptions: NullableContextOptions.Enable));

            driver = driver.WithUpdatedParseOptions(parseOptions).RunGeneratorsAndUpdateCompilation(userCode, out Compilation compilation, out _);
            return new CompiledGame(compilation, driver.GetRunResult());
        }

        public static MetadataReference ReferenceFrom(string assemblyName, string source)
        {
            return MetadataReference.CreateFromImage(EmitAssembly(assemblyName, new[] { CSharpSyntaxTree.ParseText(source) }, s_platform));
        }

        public object Run(string typeName, string methodName)
        {
            AssemblyLoadContext game = new AssemblyLoadContext("Game");
            game.LoadFromStream(new MemoryStream(s_unityEngine));
            game.LoadFromStream(new MemoryStream(s_logFly));
            game.LoadFromStream(new MemoryStream(s_unityScripting));
            Assembly assembly = game.LoadFromStream(new MemoryStream(Emit(Compilation)));
            return assembly.GetType(typeName, throwOnError: true).GetMethod(methodName).Invoke(null, null);
        }

        private static bool IsMissingDocumentationInUserCode(Diagnostic diagnostic)
        {
            return diagnostic.Id == "CS1591" && diagnostic.Location.SourceTree.FilePath.StartsWith(UserFileName, StringComparison.Ordinal);
        }

        private static byte[] CompileFolder(string assemblyName, string folder, params byte[][] references)
        {
            CSharpParseOptions parseOptions = new CSharpParseOptions(LanguageVersion.CSharp9);
            IEnumerable<SyntaxTree> files = Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, folder), "*.cs")
                .Select(path => CSharpSyntaxTree.ParseText(File.ReadAllText(path), parseOptions, path));
            return EmitAssembly(assemblyName, files, s_platform.AddRange(references.Select(image => MetadataReference.CreateFromImage(image))));
        }

        private static byte[] EmitAssembly(string assemblyName, IEnumerable<SyntaxTree> files, IEnumerable<MetadataReference> references)
        {
            return Emit(CSharpCompilation.Create(assemblyName, files, references, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)));
        }

        private static byte[] Emit(Compilation compilation)
        {
            using MemoryStream image = new MemoryStream();
            EmitResult result = compilation.Emit(image);
            if (!result.Success)
            {
                throw new InvalidOperationException(string.Join(Environment.NewLine, result.Diagnostics));
            }

            return image.ToArray();
        }
    }
}
