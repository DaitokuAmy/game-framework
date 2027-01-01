using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace GameFramework.Analyzers {
    /// <summary>XML ドキュメントの書式と引数名の整合を検査する</summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class CodingDocumentationAnalyzer : DiagnosticAnalyzer {
        /// <summary>指定ファイル検査用のアセンブリ名</summary>
        public const string CheckAssemblyName = "GameFramework.CodingCheck";

        private static readonly DiagnosticDescriptor s_summaryRule = new(
            "GFC001", "Follow XML summary layout", "{0}", "Coding", DiagnosticSeverity.Warning, true);
        private static readonly DiagnosticDescriptor s_parameterRule = new(
            "GFC002", "Match documented parameters to the declaration", "{0}", "Coding", DiagnosticSeverity.Warning, true);

        /// <inheritdoc/>
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(s_summaryRule, s_parameterRule);

        /// <inheritdoc/>
        public override void Initialize(AnalysisContext context) {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterCompilationStartAction(start => {
                var name = start.Compilation.AssemblyName ?? "";
                if (SampleGameRoles.IsRuntimeAssembly(name) || name is "SampleGame.Editor" or "SampleGame.Tests.Editor"
                    or "SampleGameEngine" or "SampleGameEngine.Editor" or "GameFramework"
                    || name.StartsWith("GameFramework.", StringComparison.Ordinal)) {
                    start.RegisterSyntaxTreeAction(AnalyzeTree);
                }
            });
        }

        /// <summary>
        /// XML トリビアを含む構文木から宣言に付いたコメントを検査する
        /// </summary>
        /// <param name="context">構文木の解析コンテキスト</param>
        private static void AnalyzeTree(SyntaxTreeAnalysisContext context) {
            var tree = context.Tree;
            var root = tree.GetRoot(context.CancellationToken);
            if (tree.Options is CSharpParseOptions { DocumentationMode: DocumentationMode.None } options) {
                root = CSharpSyntaxTree.ParseText(tree.GetText(context.CancellationToken),
                    options.WithDocumentationMode(DocumentationMode.Parse), tree.FilePath, context.CancellationToken)
                    .GetRoot(context.CancellationToken);
            }

            foreach (var trivia in root.DescendantTrivia()) {
                if (trivia.GetStructure() is not DocumentationCommentTriviaSyntax comment
                    || trivia.Token.Parent?.AncestorsAndSelf().OfType<MemberDeclarationSyntax>().FirstOrDefault() is not { } member
                    || member.GetFirstToken() != trivia.Token) {
                    continue;
                }

                var elements = comment.Content.OfType<XmlElementSyntax>().ToArray();
                var summary = elements.FirstOrDefault(element => element.StartTag.Name.LocalName.ValueText == "summary");
                if (summary != null) {
                    AnalyzeSummary(context, member, summary);
                }

                var parameters = member switch {
                    BaseMethodDeclarationSyntax method => method.ParameterList.Parameters,
                    DelegateDeclarationSyntax declaration => declaration.ParameterList.Parameters,
                    IndexerDeclarationSyntax indexer => indexer.ParameterList.Parameters,
                    _ => default,
                };
                if (member is BaseMethodDeclarationSyntax or DelegateDeclarationSyntax or IndexerDeclarationSyntax) {
                    AnalyzeParameters(context, comment, parameters, summary != null);
                }
            }
        }

        /// <summary>
        /// 宣言の種類に応じて summary の行配置を判定する
        /// </summary>
        /// <param name="context">構文木の解析コンテキスト</param>
        /// <param name="member">コメントが付いた宣言</param>
        /// <param name="summary">summary 要素</param>
        private static void AnalyzeSummary(SyntaxTreeAnalysisContext context, MemberDeclarationSyntax member, XmlElementSyntax summary) {
            if (summary.StartTag.ContainsDiagnostics || summary.EndTag.ContainsDiagnostics || summary.EndTag.IsMissing) {
                return;
            }

            var tree = context.Tree;
            var opening = tree.GetLineSpan(summary.StartTag.Span);
            var closing = tree.GetLineSpan(summary.EndTag.Span);
            var openLine = opening.EndLinePosition.Line;
            var closeLine = closing.StartLinePosition.Line;
            if (member is PropertyDeclarationSyntax or EnumMemberDeclarationSyntax
                && opening.StartLinePosition.Line != closing.EndLinePosition.Line) {
                context.ReportDiagnostic(Diagnostic.Create(s_summaryRule, tree.GetLocation(summary.StartTag.Span),
                    "Keep the summary of a property or enum member on one line."));
            }

            if (member is BaseMethodDeclarationSyntax) {
                var lines = tree.GetText(context.CancellationToken).Lines;
                var afterOpen = lines[openLine].ToString().Substring(summary.StartTag.Span.End - lines[openLine].Start);
                var beforeClose = lines[closeLine].ToString().Substring(0, summary.EndTag.SpanStart - lines[closeLine].Start).Trim();
                if (closeLine - openLine < 2 || !string.IsNullOrWhiteSpace(afterOpen) || beforeClose is not ("///" or "*" or "")) {
                    context.ReportDiagnostic(Diagnostic.Create(s_summaryRule, tree.GetLocation(summary.StartTag.Span),
                        "Put the method or constructor summary text between separate opening and closing tag lines."));
                }
            }
        }

        /// <summary>
        /// ローカルの param タグと実際の引数宣言を照合する
        /// </summary>
        /// <param name="context">構文木の解析コンテキスト</param>
        /// <param name="comment">宣言の XML コメント</param>
        /// <param name="parameters">宣言した引数の一覧</param>
        /// <param name="hasSummary">ローカルに summary があるか</param>
        private static void AnalyzeParameters(SyntaxTreeAnalysisContext context, DocumentationCommentTriviaSyntax comment,
            SeparatedSyntaxList<ParameterSyntax> parameters, bool hasSummary) {
            var names = new HashSet<string>(parameters.Select(parameter => parameter.Identifier.ValueText), StringComparer.Ordinal);
            var documentedNames = new HashSet<string>(StringComparer.Ordinal);
            var ownsDocumentation = hasSummary && !comment.DescendantNodes().Any(node => node switch {
                XmlElementSyntax element => element.StartTag.Name.LocalName.ValueText is "inheritdoc" or "include",
                XmlEmptyElementSyntax element => element.Name.LocalName.ValueText is "inheritdoc" or "include",
                _ => false,
            });
            foreach (var node in comment.Content) {
                var (tag, attributes) = node switch {
                    XmlElementSyntax element => (element.StartTag.Name.LocalName.ValueText, element.StartTag.Attributes),
                    XmlEmptyElementSyntax element => (element.Name.LocalName.ValueText, element.Attributes),
                    _ => (null, default),
                };
                if (tag != "param") {
                    continue;
                }

                var name = attributes.OfType<XmlNameAttributeSyntax>().FirstOrDefault()?.Identifier.Identifier.ValueText;
                var location = context.Tree.GetLocation(node.Span);
                if (string.IsNullOrEmpty(name) || !names.Contains(name)) {
                    context.ReportDiagnostic(Diagnostic.Create(s_parameterRule, location,
                        $"The param tag '{name}' must name a declared parameter."));
                }
                else if (!documentedNames.Add(name)) {
                    context.ReportDiagnostic(Diagnostic.Create(s_parameterRule, location,
                        $"Document parameter '{name}' only once."));
                }
            }

            if (!ownsDocumentation) {
                return;
            }

            foreach (var parameter in parameters) {
                if (!parameter.Identifier.IsMissing && !documentedNames.Contains(parameter.Identifier.ValueText)) {
                    context.ReportDiagnostic(Diagnostic.Create(s_parameterRule, context.Tree.GetLocation(parameter.Identifier.Span),
                        $"Add a param description for '{parameter.Identifier.ValueText}'."));
                }
            }
        }
    }
}
