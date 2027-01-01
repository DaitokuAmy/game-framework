using System;
using System.Collections.Immutable;
using System.IO;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace GameFramework.Analyzers {
    /// <summary>DTO のファイル名と型宣言を検査する</summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class DtoDeclarationAnalyzer : DiagnosticAnalyzer {
        private const string DtoFileName = "DataTransferObjects.cs";

        private static readonly DiagnosticDescriptor s_rule = new(
            "GFSG003", "Follow DTO declaration conventions",
            "'{0}': {1}", "Architecture", DiagnosticSeverity.Warning, true);

        /// <inheritdoc/>
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(s_rule);

        /// <inheritdoc/>
        public override void Initialize(AnalysisContext context) {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterCompilationStartAction(start => {
                if (SampleGameRoles.IsRuntimeAssembly(start.Compilation.AssemblyName)) {
                    start.RegisterSymbolAction(AnalyzeType, SymbolKind.NamedType);
                }
            });
        }

        /// <summary>
        /// DTO と DTO ファイル内のトップレベル型の宣言を検査する
        /// </summary>
        /// <param name="context">型の解析コンテキスト</param>
        private static void AnalyzeType(SymbolAnalysisContext context) {
            var type = (INamedTypeSymbol)context.Symbol;
            var hasDtoSuffix = type.Name.EndsWith("Dto", StringComparison.Ordinal);
            foreach (var location in type.Locations) {
                if (!location.IsInSource) {
                    continue;
                }

                var inDtoFile = Path.GetFileName(location.SourceTree.FilePath) == DtoFileName;
                if (!inDtoFile && hasDtoSuffix) {
                    context.ReportDiagnostic(Diagnostic.Create(s_rule, location, type.Name, $"declare it in '{DtoFileName}'"));
                }

                if (inDtoFile && type.ContainingType == null && !hasDtoSuffix) {
                    context.ReportDiagnostic(Diagnostic.Create(s_rule, location, type.Name, "use the 'Dto' suffix"));
                }
            }

            if (hasDtoSuffix && (type.TypeKind is not (TypeKind.Class or TypeKind.Struct) || type.IsStatic)) {
                context.ReportDiagnostic(Diagnostic.Create(s_rule, type.Locations[0], type.Name, "declare an instance class or struct"));
            }
        }
    }
}
