using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using GameFramework.Analyzers;
using GameFramework.CodingCheck;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

var applyFixes = args.FirstOrDefault() == "--fix";
var pathComparer = OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
var paths = (applyFixes ? args.Skip(1) : args).Select(Path.GetFullPath).Distinct(pathComparer).ToArray();
if (paths.Length == 0 || paths.Any(path => !File.Exists(path) || !path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))) {
    Console.Error.WriteLine("Specify [--fix] followed by one or more existing C# source files.");
    return 2;
}

var syntaxTrees = paths.Select(path => CSharpSyntaxTree.ParseText(File.ReadAllText(path), path: path)).ToArray();
var compilation = CSharpCompilation.Create(CodingDocumentationAnalyzer.CheckAssemblyName, syntaxTrees);
var analyzers = ImmutableArray.Create<DiagnosticAnalyzer>(new CodingDocumentationAnalyzer());
var diagnostics = await compilation.WithAnalyzers(analyzers).GetAnalyzerDiagnosticsAsync();
if (applyFixes && !diagnostics.Any(diagnostic => diagnostic.Id == "AD0001")) {
    var fixedCount = 0;
    foreach (var tree in syntaxTrees) {
        var changes = SummaryLayoutFixer.GetChanges(tree, diagnostics);
        if (changes.Count == 0) {
            continue;
        }

        var text = tree.GetText();
        var updated = text.WithChanges(changes);
        var temporary = tree.FilePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try {
            File.WriteAllText(temporary, updated.ToString());
            if (!string.Equals(File.ReadAllText(tree.FilePath), text.ToString(), StringComparison.Ordinal)) {
                Console.Error.WriteLine($"The file changed while checking it: {tree.FilePath}");
                return 2;
            }

            File.Move(temporary, tree.FilePath, overwrite: true);
        }
        finally {
            File.Delete(temporary);
        }

        compilation = compilation.ReplaceSyntaxTree(tree, tree.WithChangedText(updated));
        fixedCount += changes.Count;
    }

    if (fixedCount > 0) {
        Console.WriteLine($"GFC001 automatically fixed: {fixedCount}");
        diagnostics = await compilation.WithAnalyzers(analyzers).GetAnalyzerDiagnosticsAsync();
    }
}
foreach (var diagnostic in diagnostics.OrderBy(diagnostic => diagnostic.Location.SourceTree?.FilePath, StringComparer.Ordinal)
    .ThenBy(diagnostic => diagnostic.Location.SourceSpan.Start)) {
    Console.WriteLine(diagnostic.ToString());
}

return diagnostics.Any(diagnostic => diagnostic.Id == "AD0001") ? 2 : diagnostics.Length == 0 ? 0 : 1;
