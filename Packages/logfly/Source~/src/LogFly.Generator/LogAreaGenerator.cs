using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace LogFly.Generator
{
    [Generator(LanguageNames.CSharp)]
    public sealed class LogAreaGenerator : IIncrementalGenerator
    {
        public void Initialize(IncrementalGeneratorInitializationContext context)
        {
            IncrementalValuesProvider<LogAreaClass> logAreaClasses = context.SyntaxProvider
                .ForAttributeWithMetadataName(
                    "LogFly.LogAreaAttribute",
                    (node, _) => node is TypeDeclarationSyntax,
                    (attributedClass, _) => LogAreaClass.Read(attributedClass))
                .Where(logAreaClass => logAreaClass != null);

            IncrementalValueProvider<string> everyCallSymbol = context.ParseOptionsProvider
                .Select((parseOptions, _) => parseOptions.PreprocessorSymbolNames.Contains("UNITY_6000_6_OR_NEWER") ? "UNITY_INCLUDE_INSTRUMENTATION" : "DEVELOPMENT_BUILD");
            IncrementalValueProvider<bool> knowsNoAutoStaticsCleanup = context.CompilationProvider
                .Select((compilation, _) => KnowsNoAutoStaticsCleanup(compilation));

            context.RegisterSourceOutput(
                logAreaClasses.Combine(everyCallSymbol).Combine(knowsNoAutoStaticsCleanup),
                (sourceContext, input) => AddLogMethods(sourceContext, input.Left.Left, input.Left.Right, input.Right));
        }

        private static bool KnowsNoAutoStaticsCleanup(Compilation compilation)
        {
            INamedTypeSymbol attribute = compilation.GetTypeByMetadataName("Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanupAttribute");
            return attribute != null && compilation.IsSymbolAccessibleWithin(attribute, compilation.Assembly);
        }

        private static void AddLogMethods(SourceProductionContext context, LogAreaClass logAreaClass, string everyCallSymbol, bool knowsNoAutoStaticsCleanup)
        {
            if (logAreaClass.Diagnostic != null)
            {
                context.ReportDiagnostic(logAreaClass.Diagnostic);
                return;
            }

            context.AddSource(logAreaClass.GeneratedFileName, LogMethodsSource.Write(logAreaClass, everyCallSymbol, knowsNoAutoStaticsCleanup));
        }
    }
}
