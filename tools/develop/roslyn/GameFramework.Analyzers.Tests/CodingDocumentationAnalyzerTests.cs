using System.Collections.Immutable;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Xunit;

namespace GameFramework.Analyzers.Tests {
    /// <summary>Coding Examples の XML コメント書式と例外を検証する</summary>
    public sealed class CodingDocumentationAnalyzerTests {
        /// <summary>
        /// 規約に沿う宣言と修正が必要な宣言を判別する
        /// </summary>
        /// <param name="member">検査する宣言</param>
        /// <param name="ids">期待される診断 ID の配列</param>
        [Theory]
        [InlineData("/// <summary>Now</summary>\npublic int Value { get; }", new string[0])]
        [InlineData("/// <summary>\n/// Now\n/// </summary>\npublic int Value { get; }", new[] { "GFC001" })]
        [InlineData("public enum State {\n/// <summary>\n/// Idle\n/// </summary>\nIdle }", new[] { "GFC001" })]
        [InlineData("/// <summary>Run</summary>\npublic void Run() {}", new[] { "GFC001" })]
        [InlineData("/// <summary>\n/// Run\n/// More\n/// </summary>\npublic void Run() {}", new string[0])]
        [InlineData("/// <summary>\n/// Run\n/// </summary>\n/// <param name=\"old\">Input</param>\npublic void Run(int value) {}", new[] { "GFC002", "GFC002" })]
        [InlineData("/// <summary>\n/// Run\n/// </summary>\n/// <param name=\"value\">Input</param>\n/// <param name=\"value\">Duplicate</param>\npublic void Run(int value) {}", new[] { "GFC002" })]
        [InlineData("/// <inheritdoc/>\npublic void Run(int value) {}", new string[0])]
        [InlineData("/// <summary><inheritdoc/></summary>\npublic int this[int value] => value;", new string[0])]
        public async Task Documentation(string member, string[] ids) {
            var tree = CSharpSyntaxTree.ParseText("class Sample {\n" + member + "\n}", options: new CSharpParseOptions(
                documentationMode: DocumentationMode.None), path: "Sample.cs");
            var compilation = CSharpCompilation.Create(CodingDocumentationAnalyzer.CheckAssemblyName, new[] { tree });
            var diagnostics = await compilation.WithAnalyzers(ImmutableArray.Create<DiagnosticAnalyzer>(
                new CodingDocumentationAnalyzer())).GetAnalyzerDiagnosticsAsync();

            Assert.Equal(ids, diagnostics.Select(diagnostic => diagnostic.Id).ToArray());
            Assert.All(diagnostics, diagnostic => {
                Assert.Equal(DiagnosticSeverity.Warning, diagnostic.Severity);
                Assert.Same(tree, diagnostic.Location.SourceTree);
            });
        }
    }
}
