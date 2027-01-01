using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace GameFramework.CodingCheck {
    /// <summary>本文を保ったまま単純な XML summary の行配置を整える</summary>
    public static class SummaryLayoutFixer {
        /// <summary>
        /// GFC001 を解消できる変更を元の構文木の位置で返す
        /// </summary>
        /// <param name="tree">診断対象の構文木</param>
        /// <param name="diagnostics">構文木に対応する診断</param>
        public static IReadOnlyList<TextChange> GetChanges(SyntaxTree tree, IEnumerable<Diagnostic> diagnostics) {
            var root = tree.GetRoot();
            var text = tree.GetText();
            var changes = new List<TextChange>();
            foreach (var diagnostic in diagnostics.Where(diagnostic => diagnostic.Id == "GFC001" && diagnostic.Location.SourceTree == tree)) {
                var tag = root.FindNode(diagnostic.Location.SourceSpan, findInsideTrivia: true, getInnermostNodeForTie: true);
                if (tag.Parent is XmlElementSyntax summary && summary.Content.All(node => node is XmlTextSyntax)
                    && summary.StartTag.Attributes.Count == 0 && TryCreateChange(text, summary, out var change)) {
                    changes.Add(change);
                }
            }

            return changes.OrderBy(change => change.Span.Start).ToArray();
        }

        /// <summary>
        /// 独立した行コメントにある空白とタグの位置だけを更新する
        /// </summary>
        /// <param name="text">元のファイルのテキスト</param>
        /// <param name="summary">書式違反の summary 要素</param>
        /// <param name="change">適用できる場合のテキスト変更</param>
        private static bool TryCreateChange(SourceText text, XmlElementSyntax summary, out TextChange change) {
            change = default;
            var first = text.Lines.GetLineFromPosition(summary.StartTag.SpanStart);
            var last = text.Lines.GetLineFromPosition(summary.EndTag.SpanStart);
            if (summary.StartTag.Span.End > first.End || summary.EndTag.Span.End > last.End
                || !string.IsNullOrWhiteSpace(text.ToString(TextSpan.FromBounds(summary.EndTag.Span.End, last.End)))) {
                return false;
            }

            var prefix = text.ToString(TextSpan.FromBounds(first.Start, summary.StartTag.SpanStart));
            if (prefix.Trim() != "///") {
                return false;
            }

            var body = new List<string>();
            for (var index = first.LineNumber; index <= last.LineNumber; index++) {
                var line = text.Lines[index];
                var lineText = line.ToString();
                if (!lineText.StartsWith(prefix, StringComparison.Ordinal)) {
                    return false;
                }

                var start = index == first.LineNumber ? summary.StartTag.Span.End : line.Start + prefix.Length;
                var end = index == last.LineNumber ? summary.EndTag.SpanStart : line.End;
                if (start > end) {
                    return false;
                }

                body.Add(text.ToString(TextSpan.FromBounds(start, end)));
            }

            var bodyLines = body.SkipWhile(string.IsNullOrWhiteSpace).Reverse().SkipWhile(string.IsNullOrWhiteSpace).Reverse().ToArray();
            if (bodyLines.Length == 0) {
                return false;
            }

            var startTag = summary.StartTag.ToString();
            var endTag = summary.EndTag.ToString();
            var member = summary.Ancestors().OfType<DocumentationCommentTriviaSyntax>().FirstOrDefault()
                ?.ParentTrivia.Token.Parent?.AncestorsAndSelf().OfType<MemberDeclarationSyntax>().FirstOrDefault();
            string replacement;
            if (member is BaseMethodDeclarationSyntax) {
                var newline = text.ToString(TextSpan.FromBounds(first.End, first.EndIncludingLineBreak));
                bodyLines[0] = bodyLines[0].TrimStart();
                bodyLines[bodyLines.Length - 1] = bodyLines[bodyLines.Length - 1].TrimEnd();
                replacement = string.Join(newline, new[] { prefix + startTag }
                    .Concat(bodyLines.Select(line => prefix + line)).Concat(new[] { prefix + endTag }));
            }
            else if (member is PropertyDeclarationSyntax or EnumMemberDeclarationSyntax && bodyLines.Length == 1) {
                replacement = prefix + startTag + bodyLines[0].Trim() + endTag;
            }
            else {
                return false;
            }

            change = new TextChange(TextSpan.FromBounds(first.Start, last.End), replacement);
            return true;
        }
    }
}
