using System;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace GameFramework.Analyzers {
    /// <summary>手続き型とその契約の接尾辞と配置を検査する</summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class SuffixPlacementAnalyzer : DiagnosticAnalyzer {
        private static readonly DiagnosticDescriptor s_rule = new(
            "GFSG002", "Follow procedure naming and placement",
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
        /// 役割に対応する名前と所属アセンブリを確認する
        /// </summary>
        /// <param name="context">型の解析コンテキスト</param>
        private static void AnalyzeType(SymbolAnalysisContext context) {
            var type = (INamedTypeSymbol)context.Symbol;
            if (type.TypeKind is not (TypeKind.Class or TypeKind.Interface)) {
                return;
            }

            var isContract = type.TypeKind == TypeKind.Interface;
            var namedRole = SampleGameRoles.GetNamedRole(type.Name);
            var role = isContract ? namedRole : SampleGameRoles.GetContractRole(type) ?? namedRole;
            var expectedLayer = role switch {
                "Repository" or "Gateway" => isContract ? SampleGameRoles.Application : SampleGameRoles.Infrastructure,
                "UseCase" when !isContract => SampleGameRoles.Application,
                "Presenter" when !isContract => SampleGameRoles.Presentation,
                "DomainService" when !isContract => SampleGameRoles.DomainService,
                _ => null,
            };

            var layer = type.ContainingAssembly.Name;
            var location = type.Locations[0];
            if (role != namedRole) {
                context.ReportDiagnostic(Diagnostic.Create(s_rule, location, type.Name, $"use the '{role}' suffix"));
            }

            if (isContract && expectedLayer != null && !type.Name.StartsWith("I", StringComparison.Ordinal)) {
                context.ReportDiagnostic(Diagnostic.Create(s_rule, location, type.Name, "use the 'I' prefix for the contract"));
            }

            if (expectedLayer != null && layer != expectedLayer) {
                context.ReportDiagnostic(Diagnostic.Create(s_rule, location, type.Name, $"declare it in '{expectedLayer}'"));
            }

            if (!isContract && role == "Processor" && layer is not (SampleGameRoles.Application or SampleGameRoles.DomainService)) {
                context.ReportDiagnostic(Diagnostic.Create(s_rule, location, type.Name, "declare it in Application or DomainService"));
            }
        }
    }
}
