using System;
using System.Collections.Immutable;
using System.Linq;
using System.Threading.Tasks;
using GameFramework.CodingCheck;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Xunit;

namespace GameFramework.Analyzers.Tests {
    /// <summary>書式の自動修正と再検査を検証する</summary>
    public sealed class SummaryLayoutFixerTests {
        /// <summary>
        /// 単純なコメントだけを整形し、残った診断を区別する
        /// </summary>
        /// <param name="newline">入力ファイルの改行</param>
        [Theory]
        [InlineData("\n")]
        [InlineData("\r\n")]
        public async Task FixesLayoutWithoutChangingCode(string newline) {
            var source = """
                class Sample {
                    /// <summary>Run</summary>
                    void Run(int value) {}
                    /// <summary>
                    /// Current
                    /// </summary>
                    int Value => 1;
                    /// <summary>Call <see cref="Run"/></summary>
                    void Other() {}
                }
                """.ReplaceLineEndings(newline);
            var tree = CSharpSyntaxTree.ParseText(source, path: "Sample.cs");
            var analyzer = ImmutableArray.Create<DiagnosticAnalyzer>(new CodingDocumentationAnalyzer());
            var compilation = CSharpCompilation.Create(CodingDocumentationAnalyzer.CheckAssemblyName, new[] { tree });
            var originalDiagnostics = await compilation.WithAnalyzers(analyzer).GetAnalyzerDiagnosticsAsync();
            var changes = SummaryLayoutFixer.GetChanges(tree, originalDiagnostics);
            var updatedTree = tree.WithChangedText(tree.GetText().WithChanges(changes));
            var updatedCompilation = compilation.ReplaceSyntaxTree(tree, updatedTree);
            var remaining = await updatedCompilation.WithAnalyzers(analyzer).GetAnalyzerDiagnosticsAsync();

            Assert.Equal(2, changes.Count);
            Assert.Contains(string.Join(newline, "    /// <summary>", "    /// Run", "    /// </summary>"), updatedTree.ToString(), StringComparison.Ordinal);
            Assert.Contains("/// <summary>Current</summary>", updatedTree.ToString(), StringComparison.Ordinal);
            Assert.Contains("/// <summary>Call <see cref=\"Run\"/></summary>", updatedTree.ToString(), StringComparison.Ordinal);
            Assert.Equal(tree.GetRoot().DescendantTokens().Select(token => (token.RawKind, token.Text)),
                updatedTree.GetRoot().DescendantTokens().Select(token => (token.RawKind, token.Text)));
            Assert.Equal(new[] { "GFC001", "GFC002" }, remaining.Select(diagnostic => diagnostic.Id).OrderBy(id => id));
            Assert.Empty(SummaryLayoutFixer.GetChanges(updatedTree, remaining));
        }
    }
}
