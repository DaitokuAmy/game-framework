using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace GameFramework.Analyzers {
    /// <summary>同じ層の手続き型同士の呼び出しを検査する</summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class ProcedureCallAnalyzer : DiagnosticAnalyzer {
        private static readonly DiagnosticDescriptor s_rule = new(
            "GFSG001", "Avoid calls between procedures in the same layer",
            "'{0}' cannot access '{1}' in the same procedure layer", "Architecture", DiagnosticSeverity.Warning, true);

        /// <inheritdoc/>
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(s_rule);

        /// <inheritdoc/>
        public override void Initialize(AnalysisContext context) {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterCompilationStartAction(start => {
                if (SampleGameRoles.IsRuntimeAssembly(start.Compilation.AssemblyName)) {
                    start.RegisterOperationAction(AnalyzeAccess, OperationKind.Invocation, OperationKind.PropertyReference, OperationKind.MethodReference);
                }
            });
        }

        /// <summary>
        /// 呼び出し先と呼び出し元の層を照合する
        /// </summary>
        /// <param name="context">操作の解析コンテキスト</param>
        private static void AnalyzeAccess(OperationAnalysisContext context) {
            var source = context.ContainingSymbol.ContainingType;
            if (source == null) {
                return;
            }

            var layer = SampleGameRoles.GetProcedureLayer(source);
            if (layer == null) {
                if (source.TypeKind != TypeKind.Class || SampleGameRoles.GetNamedRole(source.Name) != "Processor") {
                    return;
                }

                layer = source.ContainingAssembly.Name;
            }

            var (member, receiver) = context.Operation switch {
                IInvocationOperation invocation => ((ISymbol)invocation.TargetMethod, invocation.Instance),
                IPropertyReferenceOperation property => (property.Property, property.Instance),
                IMethodReferenceOperation method => (method.Method, method.Instance),
                _ => (null, null),
            };

            if (member?.ContainingType == null) {
                return;
            }

            if (receiver is IConditionalAccessInstanceOperation) {
                for (var parent = context.Operation.Parent; parent != null; parent = parent.Parent) {
                    if (parent is IConditionalAccessOperation conditional) {
                        receiver = conditional.Operation;
                        break;
                    }
                }
            }

            var instance = receiver;
            while (instance is IConversionOperation conversion) {
                instance = conversion.Operand;
            }

            if (instance is IInstanceReferenceOperation { ReferenceKind: InstanceReferenceKind.ContainingTypeInstance }) {
                return;
            }

            var receiverType = receiver?.Type as INamedTypeSymbol;
            var target = SampleGameRoles.GetProcedureLayer(receiverType) != null ? receiverType : member.ContainingType;
            if (!SymbolEqualityComparer.Default.Equals(source.OriginalDefinition, target.OriginalDefinition)
                && SampleGameRoles.GetProcedureLayer(target) == layer) {
                context.ReportDiagnostic(Diagnostic.Create(s_rule, context.Operation.Syntax.GetLocation(), source.Name, member.ToDisplayString()));
            }
        }
    }
}
